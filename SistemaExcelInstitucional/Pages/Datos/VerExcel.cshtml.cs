using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Drawing;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SistemaExcelInstitucional.Data;
using System.Text.Json;

namespace SistemaExcelInstitucional.Pages.Datos
{
    public class VerExcelModel : PageModel
    {
        private readonly AppDbContext _context;

        //public List<List<string>> Filas { get; set; } = new();

        public VerExcelModel(AppDbContext context)
        {
            _context = context;
        }

        // Guardar todas las filas del Excel seleccionado
        public List<List<string>> Filas { get; set; } = new();

        // Guardar los encabezados del Excel
        public List<string> Encabezados { get; set; } = new();

        public int ArchivoID { get; set; }
        public void OnGet(int archivoId)
        {
            ArchivoID = archivoId;
            //var datos = _context.DatosExcel.ToList();

            //Traer todas las filas que pertenecen a ese archivo
            //var datos = _context.DatosExcel
            //.Where(d => d.ArchivoID == archivoId)
            //.ToList();

            //Buscar el archivo para obtener sus encabezados
            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo != null)
            {
                Encabezados = JsonSerializer.Deserialize<List<string>>(archivo.EncabezadosJSON) ?? new List<string>();
            }

            //Traer las filas del Excel
            //var datos = _context.DatosExcel
            //  .AsNoTracking()
            //.Where(d => d.ArchivoID == archivoId)
            //.ToList();

            var datos = _context.DatosExcel
            .Where(d => d.ArchivoID == archivoId && d.Activo)
            .OrderBy(d => d.DatoID)
            .ToList();

            //Convertir el JSON guardado a listas normales
            foreach (var fila in datos)
            {
                //var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON);
                //Filas.Add(celdas);
                var celdas = JsonSerializer.Deserialize<List<string>>(fila.ContenidoJSON);

                if (celdas != null)
                    Filas.Add(celdas);

                //Se usa la primera fila para obtener encabezados
                //if (Filas.Any())
                //{
                  //  Encabezados = Filas.First();
                    //Filas.RemoveAt(0);
                //}
            }
        }
    }
}