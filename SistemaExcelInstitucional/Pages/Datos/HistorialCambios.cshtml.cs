using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;
using System.Text.Json;

namespace SistemaExcelInstitucional.Pages.Datos
{
    public class HistorialCambiosModel : PageModel
    {
        private readonly AppDbContext _context;

        public HistorialCambiosModel(AppDbContext context)
        {
            _context = context;
        }

        public List<dynamic> Cambios { get; set; } = new();

        public int ArchivoID { get; set; }

        public bool EsAdmin { get; set; }

        public int UltimoCambioID { get; set; }

        public IActionResult OnGet(int archivoId)
        {
            ArchivoID = archivoId;

            EsAdmin = HttpContext.Session.GetString("Rol") == "Admin"; //Reciclar historial para admin

            //Si NO es admin, validar permisos
            if (!EsAdmin)
            {
                var areaUsuario = HttpContext.Session.GetInt32("AreaID");

                var permiso = _context.PermisosArchivo
                    .FirstOrDefault(p => p.ArchivoID == archivoId && p.AreaID == areaUsuario);

                if (permiso == null || !permiso.PuedeEditar)
                {
                    return RedirectToPage("/Datos/AccesoDenegado");
                }
            }

            // Obtener las filas del archivo en orden
            var filas = _context.DatosExcel
                .Where(d => d.ArchivoID == archivoId && d.Activo)
                .OrderBy(d => d.DatoID)
                .ToList();

            // Crear mapa DatoID -> Numero de fila visible
            var mapaFilas = filas
                .Select((f, i) => new { f.DatoID, NumeroFila = i + 1 })
                .ToDictionary(x => x.DatoID, x => x.NumeroFila);

            //Obtener Historial
            //Cambios = (from h in _context.HistorialCambios
            //           join u in _context.Usuarios on h.UsuarioID equals u.UsuarioID
            //           join d in _context.DatosExcel on h.DatoID equals d.DatoID
            //           where d.ArchivoID == archivoId
            //           orderby h.FechaCambio descending
            //           select new
            //           {
            //               h.CambioID,
            //               //Usuario = u.UsuarioNombre,
            //               Usuario = EsAdmin
            //               ? u.UsuarioNombre + " (" + u.UsuarioLogin + ")"
            //               : u.UsuarioNombre + " (" + _context.Areas
            //              .FirstOrDefault(a => a.AreaID == u.AreaID).AreaNombre + ")", //Username + login en el historial admin
            //               Fila = mapaFilas.ContainsKey(d.DatoID) ? mapaFilas[d.DatoID] : -1,
            //               h.CampoModificado,
            //               h.ValorAnterior,
            //               h.ValorNuevo,
            //               h.FechaCambio
            //           }).ToList<dynamic>();

            Cambios = (from h in _context.HistorialCambios
                       join u in _context.Usuarios on h.UsuarioID equals u.UsuarioID
                       join d in _context.DatosExcel on h.DatoID equals d.DatoID into datosJoin
                       from d in datosJoin.DefaultIfEmpty() // LEFT JOIN

                           // FILTRAMOS POR ARCHIVO DESDE HISTORIAL
                       where h.ArchivoID == archivoId

                       orderby h.FechaCambio descending
                       select new
                       {
                           h.CambioID,
                           h.DatoID,
                           Usuario = EsAdmin
                               ? u.UsuarioNombre + " (" + u.UsuarioLogin + ")"
                               : u.UsuarioNombre + " (" + _context.Areas
                                   .FirstOrDefault(a => a.AreaID == u.AreaID).AreaNombre + ")",

                           //Manejo correcto de filas
                           Fila = h.DatoID == null
                               ? (int?)null
                               : (mapaFilas.ContainsKey(h.DatoID.Value)
                                   ? mapaFilas[h.DatoID.Value]
                                   : -1),

                           h.CampoModificado,
                           h.ValorAnterior,
                           h.ValorNuevo,
                           h.FechaCambio
                       }).ToList<dynamic>();

            UltimoCambioID = _context.HistorialCambios
            .Where(h => h.ArchivoID == archivoId)
            .OrderByDescending(h => h.CambioID)
            .Select(h => h.CambioID)
            .FirstOrDefault();
            return Page();
        }

        public JsonResult OnGetUltimoCambio(int archivoId)
        {
            var ultimoCambioId = _context.HistorialCambios
                .Where(h => h.ArchivoID == archivoId)
                .OrderByDescending(h => h.CambioID)
                .Select(h => h.CambioID)
                .FirstOrDefault();

            return new JsonResult(new { ultimoCambioId });
        }

        public IActionResult OnPostRestaurar(int cambioId)
        {
            var cambio = _context.HistorialCambios
                .FirstOrDefault(c => c.CambioID == cambioId);

            if (cambio == null)
                return Page();

            if (cambio.DatoID == null)
                return Page();

            var dato = _context.DatosExcel
                .FirstOrDefault(d => d.DatoID == cambio.DatoID);

            if (dato == null)
                return Page();

            var rol = HttpContext.Session.GetString("Rol");

            // Si NO es admin, validar permisos
            if (rol != "Admin")
            {
                var areaUsuario = HttpContext.Session.GetInt32("AreaID");

                var permiso = _context.PermisosArchivo
                    .FirstOrDefault(p => p.ArchivoID == dato.ArchivoID && p.AreaID == areaUsuario);

                if (permiso == null || !permiso.PuedeEditar)
                {
                    return RedirectToPage("/Datos/AccesoDenegado");
                }
            }

            var fila = JsonSerializer.Deserialize<List<string>>(dato.ContenidoJSON)
                       ?? new List<string>();

            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == dato.ArchivoID);

            if (archivo == null)
                return Page();

            var encabezados = JsonSerializer.Deserialize<List<string>>(archivo.EncabezadosJSON)
                             ?? new List<string>();

            // Buscar la columna por nombre
            var nombreCampo = (cambio.CampoModificado ?? "").Replace(" (Restaurado)", "");
            int indiceColumna = encabezados.IndexOf(nombreCampo);

            // Usar índice como respaldo
            if (indiceColumna == -1)
            {
                indiceColumna = cambio.ColumnaIndice;
            }

            // Protección contra errores
            if (indiceColumna < 0 || indiceColumna >= fila.Count)
                return RedirectToPage(new { archivoId = dato.ArchivoID });

            var valorActual = fila[indiceColumna] ?? "";
            var valorRestaurado = cambio.ValorAnterior ?? "";

            // Si ya está en el valor que queremos restaurar, no hacer nada
            if (valorActual == valorRestaurado)
                return RedirectToPage(new { archivoId = dato.ArchivoID });

            fila[indiceColumna] = valorRestaurado;
            dato.ContenidoJSON = JsonSerializer.Serialize(fila);

            var usuarioID = HttpContext.Session.GetInt32("UsuarioID") ?? 0;

            var nuevoHistorial = new HistorialCambios
            {
                ArchivoID = dato.ArchivoID,
                DatoID = dato.DatoID,
                UsuarioID = usuarioID,
                CampoModificado = (cambio.CampoModificado ?? "") + " (Restaurado)",
                ColumnaIndice = cambio.ColumnaIndice,
                ValorAnterior = valorActual,
                ValorNuevo = valorRestaurado,
                FechaCambio = DateTime.Now
            };

            _context.HistorialCambios.Add(nuevoHistorial);
            _context.SaveChanges();

            return RedirectToPage(new { archivoId = dato.ArchivoID });
        }
    }
}