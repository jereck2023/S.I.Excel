using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using SistemaExcelInstitucional.Data;
using System.Text.Json;

namespace SistemaExcelInstitucional.Pages.Datos
{
    //Esta página solo devuelve un archivo, así que no se necesita un .cshtml
    public class DescargarExcelModel : PageModel
    {
        private readonly AppDbContext _context;

        public DescargarExcelModel(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult OnGet(int archivoId)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo == null)
                return NotFound();

            var rol = HttpContext.Session.GetString("Rol");
            var areaUsuario = HttpContext.Session.GetInt32("AreaID");

            // Solo verificar permisos si NO es Admin
            if (rol != "Admin")
            {
                var permiso = _context.PermisosArchivo
                    .FirstOrDefault(p => p.ArchivoID == archivoId && p.AreaID == areaUsuario);

                if (permiso == null || !permiso.PuedeDescargar)
                {
                    return RedirectToPage("/Datos/AccesoDenegado");
                }
            }

            var encabezados = JsonSerializer.Deserialize<List<string>>(archivo.EncabezadosJSON) ?? new List<string>();

            var datos = _context.DatosExcel
                .AsNoTracking()
                .Where(d => d.ArchivoID == archivoId && d.Activo) //Con esto tendrá coincidencia con VerExcel
                .OrderBy(d => d.DatoID) //Asegurar orden consistente con VerExcel
                .ToList();

            using var package = new ExcelPackage();
            var worksheet = package.Workbook.Worksheets.Add("Datos");

            // Encabezados
            for (int i = 0; i < encabezados.Count; i++)
            {
                worksheet.Cells[1, i + 1].Value = encabezados[i];
            }

            // Filas
            int filaExcel = 2;

            foreach (var fila in datos)
            {
                var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON);

                if (celdas != null)
                {
                    for (int j = 0; j < celdas.Count; j++)
                    {
                        worksheet.Cells[filaExcel, j + 1].Value = celdas[j];
                    }
                }

                filaExcel++;
            }

            var totalFilas = datos.Count + 1; // +1 por encabezados
            var totalColumnas = encabezados.Count;

            var rango = worksheet.Cells[1, 1, totalFilas, totalColumnas];
            var tabla = worksheet.Tables.Add(rango, "TablaDatos");
            tabla.TableStyle = OfficeOpenXml.Table.TableStyles.Medium2;

            worksheet.Cells.AutoFitColumns();

            var bytes = package.GetAsByteArray();

            //Nombre registrado en la bd al descargar
            return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            archivo.NombreArchivo);
        }
    }
}