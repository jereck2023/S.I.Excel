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

        [BindProperty]
        public List<List<string>> Filas { get; set; } = new();

        [BindProperty]
        public List<string> Encabezados { get; set; } = new();

        [BindProperty]
        public List<int> FilasID { get; set; } = new();

        // Columnas eliminadas enviadas desde el frontend
        [BindProperty]
        public List<int> ColsEliminadasIndice { get; set; } = new();

        [BindProperty]
        public List<string> ColsEliminadasNombre { get; set; } = new();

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

            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            var usuarioID = HttpContext.Session.GetInt32("UsuarioID");

            if (archivo != null)
            {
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

            FilasID = datos.Select(d => d.DatoID).ToList();

            foreach (var fila in datos)
            {
                var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON) ?? new List<string>();
                while (celdas.Count < Encabezados.Count)
                    celdas.Add("");
                Filas.Add(celdas);
            }
        }

        public IActionResult OnPost(int archivoId, int pagina)
        {
            if (pagina <= 0) pagina = 1;

            var usuarioID = HttpContext.Session.GetInt32("UsuarioID") ?? 0;

            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo == null)
                return RedirectToPage("/Datos/VerExcel", new { archivoId });

            var encabezadosOriginales = JsonSerializer.Deserialize<List<string>>(archivo.EncabezadosJSON)
                                        ?? new List<string>();

            // PASO 1: Procesar columnas eliminadas
            // UN SOLO registro por columna con conteo de filas afectadas
            var colsElimOrdenadas = ColsEliminadasIndice
                .Select((idx, pos) => new
                {
                    Indice = idx,
                    Nombre = pos < ColsEliminadasNombre.Count
                        ? ColsEliminadasNombre[pos]
                        : $"Columna {idx + 1}"
                })
                .OrderByDescending(x => x.Indice)
                .ToList();

            foreach (var col in colsElimOrdenadas)
            {
                var filasAfectadas = _context.DatosExcel
                    .Where(d => d.ArchivoID == archivoId && d.Activo)
                    .ToList();

                // Guardar todos los valores eliminados no vacíos para auditoría
                var valoresEliminados = new List<string>();

                foreach (var fila in filasAfectadas)
                {
                    var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON) ?? new List<string>();
                    var valor = col.Indice < celdas.Count ? celdas[col.Indice] ?? "" : "";

                    if (!string.IsNullOrWhiteSpace(valor))
                        valoresEliminados.Add(valor.Trim());

                    // Quitar la columna del JSON de cada fila
                    if (col.Indice < celdas.Count)
                        celdas.RemoveAt(col.Indice);

                    fila.ContenidoJSON = JsonSerializer.Serialize(celdas);
                }

                int filasConDatos = valoresEliminados.Count;

                // Tomar algunos ejemplos para mostrar en pantalla sin saturar
                var ejemplos = valoresEliminados
                    .Distinct()
                    .Take(3)
                    .ToList();

                string resumen = $"{filasAfectadas.Count} fila(s) afectada(s), {filasConDatos} con datos";

                if (ejemplos.Any())
                {
                    resumen += $" | {string.Join(", ", ejemplos)}...";
                }

                // Guardar el detalle completo como JSON en ValorNuevo
                _context.HistorialCambios.Add(new HistorialCambios
                {
                    ArchivoID = archivoId,
                    DatoID = filasAfectadas.FirstOrDefault()?.DatoID,
                    UsuarioID = usuarioID,
                    CampoModificado = $"{col.Nombre} (Columna eliminada)",
                    ColumnaIndice = col.Indice,
                    ValorAnterior = resumen,
                    ValorNuevo = JsonSerializer.Serialize(valoresEliminados),
                    FechaCambio = DateTime.Now
                });
            }

            //Encabezados en el historial

            //int max = Math.Max(Encabezados.Count, encabezadosOriginales.Count);

            bool hayColumnasEliminadas = ColsEliminadasIndice != null && ColsEliminadasIndice.Any();

            if (!hayColumnasEliminadas)
            {
                int maxEncabezados = Math.Max(Encabezados.Count, encabezadosOriginales.Count);

                for (int i = 0; i < maxEncabezados; i++)
                {
                    var anterior = i < encabezadosOriginales.Count ? (encabezadosOriginales[i] ?? "").Trim() : "";
                    var nuevo = i < Encabezados.Count ? (Encabezados[i] ?? "").Trim() : "";

                    if (anterior != nuevo)
                    {
                        _context.HistorialCambios.Add(new HistorialCambios
                        {
                            ArchivoID = archivoId,
                            DatoID = null,
                            UsuarioID = usuarioID,
                            CampoModificado = $"Encabezado columna {i + 1}",
                            ColumnaIndice = i,
                            ValorAnterior = anterior,
                            ValorNuevo = nuevo,
                            FechaCambio = DateTime.Now
                        });
                    }
                }
            }
            //

            // PASO 2: Guardar encabezados nuevos
            archivo.EncabezadosJSON = JsonSerializer.Serialize(Encabezados);

            // PASO 3: Filas de la página actual para detectar eliminadas
            var datosPagina = _context.DatosExcel
                .Where(d => d.ArchivoID == archivoId && d.Activo)
                .OrderBy(d => d.DatoID)
                .Skip((pagina - 1) * FilasPorPagina)
                .Take(FilasPorPagina)
                .ToList();

            while (FilasID.Count < Filas.Count)
                FilasID.Add(0);

            // PASO 4: Actualizar / insertar filas
            for (int i = 0; i < Filas.Count; i++)
            {
                while (Filas[i].Count < Encabezados.Count)
                    Filas[i].Add("");
                while (Filas[i].Count > Encabezados.Count)
                    Filas[i].RemoveAt(Filas[i].Count - 1);

                var filaJson = JsonSerializer.Serialize(Filas[i]);

                if (FilasID[i] != 0)
                {
                    var dato = _context.DatosExcel.FirstOrDefault(d => d.DatoID == FilasID[i]);

                    if (dato != null)
                    {
                        var listaAnterior = JsonSerializer.Deserialize<List<string>>(dato.ContenidoJSON)
                                            ?? new List<string>();
                        var listaNueva = Filas[i];

                        for (int c = 0; c < Encabezados.Count; c++)
                        {
                            var valorAntes = NormalizarTexto(c < listaAnterior.Count ? listaAnterior[c] ?? "" : "");
                            var valorDespues = NormalizarTexto(c < listaNueva.Count ? listaNueva[c] ?? "" : "");

                            if (valorAntes != valorDespues)
                            {
                                _context.HistorialCambios.Add(new HistorialCambios
                                {
                                    ArchivoID = archivoId,
                                    DatoID = dato.DatoID,
                                    UsuarioID = usuarioID,
                                    CampoModificado = Encabezados[c],
                                    ColumnaIndice = c,
                                    ValorAnterior = valorAntes,
                                    ValorNuevo = valorDespues,
                                    FechaCambio = DateTime.Now
                                });
                            }
                        }

                        dato.ContenidoJSON = filaJson;
                    }
                }

                //

                //else
                //{
                //    _context.DatosExcel.Add(new DatosExcel
                //    {
                //        ArchivoID = archivoId,
                //        ContenidoJSON = filaJson,
                //        FechaCarga = DateTime.Now,
                //        AreaID = HttpContext.Session.GetInt32("AreaID") ?? 1,
                //        UsuarioID = usuarioID,
                //        Activo = true
                //    });
                //}

                //
                else
                {
                    var nuevaFila = new DatosExcel
                    {
                        ArchivoID = archivoId,
                        ContenidoJSON = filaJson,
                        FechaCarga = DateTime.Now,
                        AreaID = HttpContext.Session.GetInt32("AreaID") ?? 1,
                        UsuarioID = usuarioID,
                        Activo = true
                    };

                    _context.DatosExcel.Add(nuevaFila);


                    // HISTORIAL: Fila creada (con detalle)
                    // Guardar SOLO valores no vacíos
                    var valoresNoVacios = new List<string>();

                    for (int c = 0; c < Encabezados.Count; c++)
                    {
                        var val = c < Filas[i].Count ? (Filas[i][c] ?? "").Trim() : "";

                        if (!string.IsNullOrWhiteSpace(val))
                        {
                            valoresNoVacios.Add($"{Encabezados[c]}: {val}");
                        }
                    }

                    string resumen = valoresNoVacios.Any()
                        ? $"{valoresNoVacios.Count} campo(s) con datos"
                        : "Fila vacía";

                    _context.HistorialCambios.Add(new HistorialCambios
                    {
                        ArchivoID = archivoId,
                        DatoID = null, //importante: no pertenece a fila aún
                        UsuarioID = usuarioID,
                        CampoModificado = "Fila creada",
                        ColumnaIndice = -1,
                        ValorAnterior = resumen,
                        ValorNuevo = JsonSerializer.Serialize(valoresNoVacios), // detalle
                        FechaCambio = DateTime.Now
                    });
                }
                //
            }


            //

            // PASO 5: Marcar filas eliminadas como inactivas
            // Guardar un resumen legible (campo:valor) en lugar de JSON crudo

            var idsRecibidos = FilasID.Where(id => id != 0).ToHashSet();
            var idsPagina = datosPagina.Select(d => d.DatoID).ToHashSet();

            var filasEliminar = _context.DatosExcel
                .Where(d => idsPagina.Contains(d.DatoID) && !idsRecibidos.Contains(d.DatoID))
                .ToList();

            foreach (var fila in filasEliminar)
            {
                fila.Activo = false;

                // Construir resumen legible: "Campo1: Valor1 | Campo2: Valor2 | ..."
                var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON) ?? new List<string>();
                var partes = new List<string>();
                for (int c = 0; c < Encabezados.Count; c++)
                {
                    var val = c < celdas.Count ? (celdas[c] ?? "").Trim() : "";
                    partes.Add($"{Encabezados[c]}: {val}");
                }
                var resumen = string.Join(" | ", partes);

                _context.HistorialCambios.Add(new HistorialCambios
                {
                    ArchivoID = archivoId,
                    DatoID = fila.DatoID,
                    UsuarioID = usuarioID,
                    CampoModificado = "Fila eliminada",
                    ColumnaIndice = -1,
                    // Guardamos el resumen legible, no el JSON crudo
                    ValorAnterior = resumen,
                    ValorNuevo = "",
                    FechaCambio = DateTime.Now
                });
            }

            // PASO 6: Liberar bloqueo
            archivo.EnEdicion = false;
            archivo.UsuarioEditandoID = null;
            archivo.FechaEdicion = null;

            _context.SaveChanges();

            return RedirectToPage("/Datos/VerExcel", new { archivoId });
        }

        private static string NormalizarTexto(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            return texto
                .Replace("\r\n", " ")
                .Replace("\n", " ")
                .Replace("\r", " ")
                .Replace("  ", " ")
                .Trim();
        }

        public IActionResult OnPostAgregarFila(int archivoId)
        {
            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo == null)
                return NotFound();

            var encabezados = JsonSerializer.Deserialize<List<string>>(archivo.EncabezadosJSON)
                             ?? new List<string>();

            var dato = new DatosExcel
            {
                ArchivoID = archivoId,
                ContenidoJSON = JsonSerializer.Serialize(Enumerable.Repeat("", encabezados.Count).ToList()),
                FechaCarga = DateTime.Now,
                AreaID = HttpContext.Session.GetInt32("AreaID") ?? 1,
                UsuarioID = HttpContext.Session.GetInt32("UsuarioID") ?? 0,
                Activo = true
            };

            _context.DatosExcel.Add(dato);
            _context.SaveChanges();

            return RedirectToPage("/Datos/EditarExcel", new { archivoId });
        }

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

            return RedirectToPage("/Datos/VerExcel", new { archivoId });
        }
    }
}