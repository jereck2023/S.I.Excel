using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ClosedXML.Excel;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;
using System.Text.Json;

namespace SistemaExcelInstitucional.Pages.Datos
{
    public class SubirExcelModel : PageModel
    {
        private readonly AppDbContext _context;

        public SubirExcelModel(AppDbContext context)
        {
            _context = context;
        }

        public string Mensaje { get; set; }

        public IActionResult OnPost(IFormFile archivoExcel)
        {
            Console.WriteLine("Entró al POST");

            if (archivoExcel == null)
            {
                Mensaje = "Seleccione un archivo";
                return Page();
            }

            using var stream = archivoExcel.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheet(1);

            var encabezados = worksheet.FirstRowUsed()
                .Cells()
                .Select(c => c.Value.ToString())
                .ToList();

            var encabezadoJSON = JsonSerializer.Serialize(encabezados);

            // Obtener usuario y área desde la sesión
            var usuarioID = HttpContext.Session.GetInt32("UsuarioID");
            var areaUsuario = HttpContext.Session.GetInt32("AreaID");

            // Crear el archivo UNA SOLA VEZ
            var archivo = new ArchivoExcel
            {
                NombreArchivo = archivoExcel.FileName,
                FechaSubida = DateTime.Now,
                UsuarioID = usuarioID ?? 0,

                //Guardar los encabezados del Excel
                EncabezadosJSON = encabezadoJSON
            };

            _context.ArchivosExcel.Add(archivo);
            _context.SaveChanges();

            _context.PermisosArchivo.Add(new PermisoArchivo
            {
                ArchivoID = archivo.ArchivoID,
                AreaID = areaUsuario ?? 0,
                PuedeVer = true,
                PuedeEditar = true,
                PuedeDescargar = true
            });

            _context.SaveChanges();

            // Recorrer filas del Excel
            foreach (var row in worksheet.RowsUsed().Skip(1))
            {
                var celdas = row.Cells().Select(c => c.Value.ToString()).ToList();

                var datos = new DatosExcel
                {
                    ArchivoID = archivo.ArchivoID,
                    AreaID = areaUsuario ?? 0,
                    UsuarioID = usuarioID ?? 0,
                    FechaCarga = DateTime.Now,
                    ContenidoJSON = JsonSerializer.Serialize(celdas)
                };

                _context.DatosExcel.Add(datos);
            }

            _context.SaveChanges();

            var filas = worksheet.RangeUsed().RowsUsed().Count();
            Mensaje = $"Archivo leído correctamente. Filas detectadas: {filas}";

            return Page();
        }
    }
}