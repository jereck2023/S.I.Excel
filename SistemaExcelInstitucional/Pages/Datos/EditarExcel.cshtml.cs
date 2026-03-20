using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;
using System.Text.Json;

namespace SistemaExcelInstitucional.Pages.Datos
{
    public class EditarExcelModel : PageModel
    {
        private readonly AppDbContext _context;

        public EditarExcelModel(AppDbContext context)
        {
            _context = context;
        }

        // Filas del Excel
        [BindProperty]
        public List<List<string>> Filas { get; set; } = new();

        // Encabezados
        [BindProperty]
        public List<string> Encabezados { get; set; } = new();

        [BindProperty]
        public List<int> FilasID { get; set; } = new();

        public int ArchivoID { get; set; }

        public int PaginaActual { get; set; } = 1;
        public int TotalPaginas { get; set; }
        public int FilasPorPagina { get; set; } = 1000;

        public void OnGet(int archivoId, int pagina = 1) 
        {
            PaginaActual = pagina;
            ArchivoID = archivoId;

            var areaUsuario = HttpContext.Session.GetInt32("AreaID");

            var permiso = _context.PermisosArchivo
                .FirstOrDefault(p => p.ArchivoID == archivoId && p.AreaID == areaUsuario);

            if (permiso == null || !permiso.PuedeEditar)
            {
                Response.Redirect("/Datos/AccesoDenegado");
                return;
            }



            // Cargar archivos
            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            // AQUI VA EL CONTROL DE EDICION
            var usuarioID = HttpContext.Session.GetInt32("UsuarioID");

 
            if (archivo != null)
            {
                // Timeout de edición (5 minutos)
                if (archivo.EnEdicion == true && archivo.FechaEdicion != null)
                {
                    var minutos = (DateTime.Now - archivo.FechaEdicion.Value).TotalMinutes;

                    if (minutos > 5)
                    {
                        archivo.EnEdicion = false;
                        archivo.UsuarioEditandoID = null;
                        archivo.FechaEdicion = null;

                        _context.SaveChanges();
                    }
                }

                if (archivo.EnEdicion == true && archivo.UsuarioEditandoID != usuarioID)
                {
                    Response.Redirect($"/Datos/Bloqueado/{archivoId}");
                    return;
                }

                archivo.EnEdicion = true;
                archivo.UsuarioEditandoID = usuarioID;
                archivo.FechaEdicion = DateTime.Now;

                _context.SaveChanges();

                Encabezados = JsonSerializer.Deserialize<List<string>>(archivo.EncabezadosJSON) ?? new List<string>();
            }

            var query = _context.DatosExcel
                .AsNoTracking()
                .Where(d => d.ArchivoID == archivoId && d.Activo);

            var totalFilas = query.Count();

            TotalPaginas = (int)Math.Ceiling(totalFilas / (double)FilasPorPagina);

            var datos = query
                .OrderBy(d => d.DatoID)
                .Skip((pagina - 1) * FilasPorPagina)
                .Take(FilasPorPagina)
                .ToList();

            // Obtener los IDs de las filas
            FilasID = datos.Select(d => d.DatoID).ToList();

            //Cargar contenido de filas
            foreach (var fila in datos)
            {
                //FilasID.Add(fila.DatoID);

                //var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON);

                //if (celdas != null)
                //    Filas.Add(celdas);
                var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON) ?? new List<string>();

                //Mantener la cantidad de columnas igual a los encabezados
                while (celdas.Count < Encabezados.Count)
                {
                    celdas.Add(""); //Algrega celdas vacías reales
                }

                Filas.Add(celdas);
            }
        }

        //Este OnPost termina la edición del Excel
        public IActionResult OnPost(int archivoId, int pagina)
        {
            if (pagina <= 0)
                pagina = 1;

            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            bool cambioEstructural = false;

            if (archivo != null)
            {
                var encabezadosOriginales = JsonSerializer.Deserialize<List<string>>(archivo.EncabezadosJSON) ?? new List<string>();

                // Detectar eliminación, inserción o cambio de orden de columnas
                if (Encabezados.Count != encabezadosOriginales.Count)
                {
                    cambioEstructural = true;
                }
                else
                {
                    for (int i = 0; i < Encabezados.Count; i++)
                    {
                        if (Encabezados[i] != encabezadosOriginales[i])
                        {
                            cambioEstructural = true;
                            break;
                        }
                    }
                }

                // Detectar si se eliminó una columna
                if (Encabezados.Count < encabezadosOriginales.Count)
                {
                    int indiceEliminado = -1;

                    for (int i = 0; i < encabezadosOriginales.Count; i++)
                    {
                        if (i >= Encabezados.Count || encabezadosOriginales[i] != Encabezados[i])
                        {
                            indiceEliminado = i;
                            break;
                        }
                    }

                    // Remover columna eliminada de Filas en memoria
                    if (indiceEliminado != -1)
                    {
                        for (int i = 0; i < Filas.Count; i++)
                        {
                            if (indiceEliminado < Filas[i].Count)
                                Filas[i].RemoveAt(indiceEliminado);
                        }

                        var todasLasFilas = _context.DatosExcel
                            .Where(d => d.ArchivoID == archivoId)
                            .ToList();

                        foreach (var fila in todasLasFilas)
                        {
                            var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON);
                            if (celdas != null && indiceEliminado < celdas.Count)
                                celdas.RemoveAt(indiceEliminado);

                            fila.ContenidoJSON = JsonSerializer.Serialize(celdas);
                        }
                    }
                }

                // Guardar encabezados nuevos
                archivo.EncabezadosJSON = JsonSerializer.Serialize(Encabezados);
            }

            //
            var datosPagina = _context.DatosExcel
                .Where(d => d.ArchivoID == archivoId)
                .OrderBy(d => d.DatoID)
                .Skip((pagina - 1) * FilasPorPagina)
                .Take(FilasPorPagina)
                .ToList();

            // FilasID siempre corresponde a Filas actuales
            for (int i = 0; i < Filas.Count; i++)
            {
                if (i >= FilasID.Count)
                    FilasID.Add(0);
            }

            for (int i = 0; i < Filas.Count; i++)
              {
                // Asegurar que la fila tenga la misma cantidad de celdas que columnas
                while (Filas[i].Count < Encabezados.Count)
                {
                    Filas[i].Add("");
                }

                // Si sobran celdas las elimina
                while (Filas[i].Count > Encabezados.Count)
                {
                    Filas[i].RemoveAt(Filas[i].Count - 1);
                }

                var filaJson = JsonSerializer.Serialize(Filas[i]);

                //if (FilasID[i] != 0)
                if (i < FilasID.Count && FilasID[i] != 0)
                {
                    var dato = _context.DatosExcel.FirstOrDefault(d => d.DatoID == FilasID[i]);

                    if (dato != null)
                    {
                        var valorAnterior = dato.ContenidoJSON;

                        var listaAnterior = JsonSerializer.Deserialize<List<string>>(valorAnterior) ?? new List<string>();
                        var listaNueva = Filas[i];

                        //if (valorAnterior != filaJson)
                        //if (!cambioEstructural && valorAnterior != filaJson)
                        //{
                        //    for (int c = 0; c < listaNueva.Count; c++)
                        //    {
                        //        var valorAntes = c < listaAnterior.Count ? listaAnterior[c] : "";
                        //        var valorDespues = listaNueva[c];

                        //        //if (valorAntes != valorDespues)
                        //        if ((valorAntes ?? "").Trim() != (valorDespues ?? "").Trim())
                        //        {
                        //            var nombreColumna = c < Encabezados.Count ? Encabezados[c] : $"Columna {c + 1}";

                        //            //Usar la ID del usuario para el inicio de sesion
                        //            var usuarioID = HttpContext.Session.GetInt32("UsuarioID");

                        //            var historial = new HistorialCambios
                        //            {
                        //                DatoID = dato.DatoID,
                        //                //UsuarioID = 1, //ESTO SOLO FUE PRUEBA, LOS ID VIENEN DE LA BD
                        //                UsuarioID = usuarioID ?? 0,
                        //                CampoModificado = nombreColumna,
                        //                ColumnaIndice = c,
                        //                ValorAnterior = valorAntes,
                        //                ValorNuevo = valorDespues,
                        //                FechaCambio = DateTime.Now
                        //            };

                        //            _context.HistorialCambios.Add(historial);
                        //        }
                        //    }
                        //}

                        if (!cambioEstructural)
                        {
                            int maxColumnas = Math.Max(listaAnterior.Count, listaNueva.Count);

                            for (int c = 0; c < maxColumnas; c++)
                            {
                                var valorAntes = c < listaAnterior.Count ? listaAnterior[c] ?? "" : "";
                                var valorDespues = c < listaNueva.Count ? listaNueva[c] ?? "" : "";


                                //var antes = valorAntes.Trim().Replace("\r\n", "\n");
                                //var despues = valorDespues.Trim().Replace("\r\n", "\n");

                                string Normalizar(string texto)
                                {
                                    if (string.IsNullOrEmpty(texto))
                                        return "";

                                    return texto
                                        .Replace("\r\n", " ")
                                        .Replace("\n", " ")
                                        .Replace("\r", " ")
                                        .Replace("  ", " ")
                                        .Trim();
                                }

                                Console.WriteLine($"ANTES: [{valorAntes}]");
                                Console.WriteLine($"DESPUES: [{valorDespues}]");
                                var antes = Normalizar(valorAntes);
                                var despues = Normalizar(valorDespues);

                                if (antes != despues)
                                {
                                    var nombreColumna = c < Encabezados.Count ? Encabezados[c] : $"Columna {c + 1}";

                                    var usuarioID = HttpContext.Session.GetInt32("UsuarioID");

                                    var historial = new HistorialCambios
                                    {
                                        DatoID = dato.DatoID,
                                        UsuarioID = usuarioID ?? 0,
                                        CampoModificado = nombreColumna,
                                        ColumnaIndice = c,
                                        ValorAnterior = valorAntes,
                                        ValorNuevo = valorDespues,
                                        FechaCambio = DateTime.Now
                                    };

                                    _context.HistorialCambios.Add(historial);
                                }
                            }
                        }

                        dato.ContenidoJSON = filaJson;
                    }
                }
                else
                {
                    var nuevaFila = new DatosExcel
                    {
                        ArchivoID = archivoId,
                        ContenidoJSON = filaJson,
                        FechaCarga = DateTime.Now,
                        AreaID = 1,
                        UsuarioID = 1,
                        Activo = true
                    };

                    _context.DatosExcel.Add(nuevaFila);
                }
            }


            var idsRecibidos = FilasID;

            var filasBD = _context.DatosExcel
                .Where(d => d.ArchivoID == archivoId)
                .ToList();

            var filasEliminar = filasBD
                .Where(f => !idsRecibidos.Contains(f.DatoID) //
                 && datosPagina.Any(dp => dp.DatoID == f.DatoID))
                .ToList();

            //_context.DatosExcel.RemoveRange(filasEliminar);

            foreach (var fila in filasEliminar)
            {
                fila.Activo = false;
            }

            // LIBERAR BLOQUEO DEL ARCHIVO CUANDO SE DA A GUARDAR
            var archivoEditar = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivoEditar != null)
            {
                archivoEditar.EnEdicion = false;
                archivoEditar.UsuarioEditandoID = null;
            }

            _context.SaveChanges();

            return RedirectToPage("/Datos/VerExcel", new { archivoId = archivoId });
        }

        //Agregar fila en BD
        public IActionResult OnPostAgregarFila(int archivoId)
        {
            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo == null)
                return NotFound();

            var encabezados = JsonSerializer.Deserialize<List<string>>(archivo.EncabezadosJSON)
                             ?? new List<string>();

            var nuevaFila = new List<string>();

            for (int i = 0; i < encabezados.Count; i++)
                nuevaFila.Add("");

            var dato = new DatosExcel
            {
                ArchivoID = archivoId,
                ContenidoJSON = JsonSerializer.Serialize(nuevaFila)
            };

            _context.DatosExcel.Add(dato);
            _context.SaveChanges();

            //return RedirectToPage(new { archivoId = archivoId });
            return RedirectToPage("/Datos/EditarExcel", new { archivoId = archivoId });
        }

        //Liberar el bloqueo por edicion de forma manual
        public IActionResult OnPostCancelar(int archivoId)
        {
            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo != null)
            {
                archivo.EnEdicion = false;
                archivo.UsuarioEditandoID = null;
                archivo.FechaEdicion = null;

                _context.SaveChanges();
            }

            //return RedirectToPage("/Datos/ListaExcels");
            return RedirectToPage("/Datos/VerExcel", new { archivoId = archivoId });
        }
    }
    
}