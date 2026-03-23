using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Admin.Archivos
{
    public class IndexModel : PageModel
    {
        //public List<string> Areas { get; set; }

        //[BindProperty(SupportsGet = true)]
        //public string AreaFiltro { get; set; }

        public List<Area> Areas { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? AreaFiltro { get; set; }
        //

        private readonly AppDbContext _context;

        public IndexModel(AppDbContext context)
        {
            _context = context;
        }

        public class ArchivoVista
        {
            public int ArchivoID { get; set; }
            public string NombreArchivo { get; set; }
            public string AreaNombre { get; set; }
            public string UsuarioNombre { get; set; }
            public DateTime FechaSubida { get; set; }
            public DateTime? FechaEdicion { get; set; }
            public bool? EnEdicion { get; set; }
            public int? UsuarioEditandoID { get; set; }
            public string UsuarioEditando { get; set; }
        }
        

        public List<ArchivoVista> Archivos { get; set; }

        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetString("Usuario") == null)
            {
                return RedirectToPage("/Login/Login");
            }

            if (HttpContext.Session.GetString("Rol") != "Admin")
            {
                return RedirectToPage("/Datos/ListaExcels");
            }

            //Areas = _context.Areas
            //.Select(a => a.AreaNombre)
            //.Distinct()
            //.ToList();
            Areas = _context.Areas.ToList();

            Archivos = (from archivo in _context.ArchivosExcel
                        join usuario in _context.Usuarios
                        on archivo.UsuarioID equals usuario.UsuarioID
                        join area in _context.Areas
                        on usuario.AreaID equals area.AreaID
                        where (AreaFiltro == null || usuario.AreaID == AreaFiltro)
                        select new ArchivoVista
                        {
                            ArchivoID = archivo.ArchivoID,
                            NombreArchivo = archivo.NombreArchivo,
                            AreaNombre = area.AreaNombre,
                            UsuarioNombre = usuario.UsuarioNombre + " (" + usuario.UsuarioLogin + ")",
                            FechaSubida = archivo.FechaSubida,
                            FechaEdicion = archivo.FechaEdicion,
                            EnEdicion = archivo.EnEdicion,
                            UsuarioEditandoID = archivo.UsuarioEditandoID
                        })
                        .OrderByDescending(a => a.FechaSubida)
                        .ToList();

            var usuarios = _context.Usuarios.ToList();

            foreach (var a in Archivos)
            {
                if (a.EnEdicion == true && a.UsuarioEditandoID != null)
                {
                    var user = usuarios.FirstOrDefault(u => u.UsuarioID == a.UsuarioEditandoID);

                    if (user != null)
                    {
                        var area = _context.Areas.FirstOrDefault(ar => ar.AreaID == user.AreaID);

                        a.UsuarioEditando = user.UsuarioNombre + " (" + user.UsuarioLogin + ")";
                    }
                }
            }

            return Page();
        }

        public JsonResult OnGetEstadoEdicion()
        {
            var archivos = _context.ArchivosExcel
                .Select(a => new {
                    a.ArchivoID,
                    a.EnEdicion,
                    a.UsuarioEditandoID
                })
                .ToList();

            var usuarios = _context.Usuarios.ToList();
            var areas = _context.Areas.ToList();

            var resultado = archivos.Select(a =>
            {
                string nombre = null;

                if (a.EnEdicion == true && a.UsuarioEditandoID != null)
                {
                    var user = usuarios.FirstOrDefault(u => u.UsuarioID == a.UsuarioEditandoID);

                    if (user != null)
                    {
                        nombre = user.UsuarioNombre + " (" + user.UsuarioLogin + ")";
                    }
                }

                return new
                {
                    archivoID = a.ArchivoID,
                    usuarioEditando = nombre
                };
            });

            return new JsonResult(resultado);
        }

        public IActionResult OnPostEliminar(int id)
        {
            var archivo = _context.ArchivosExcel.FirstOrDefault(a => a.ArchivoID == id);

            if (archivo != null)
            {
                var permisos = _context.PermisosArchivo
                    .Where(p => p.ArchivoID == id);

                _context.PermisosArchivo.RemoveRange(permisos);
                _context.SaveChanges(); // eliminar permisos primero

                var datos = _context.DatosExcel
                    .Where(d => d.ArchivoID == id);

                _context.DatosExcel.RemoveRange(datos);
                _context.SaveChanges(); // eliminar datos después

                _context.ArchivosExcel.Remove(archivo);
                _context.SaveChanges(); // eliminar archivo al final
            }

            return RedirectToPage();
        }
    }
}