using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Admin
{
    public class ArchivosModel : PageModel
    {
        private readonly AppDbContext _context;

        public ArchivosModel(AppDbContext context)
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

            Archivos = (from archivo in _context.ArchivosExcel
                        join usuario in _context.Usuarios
                        on archivo.UsuarioID equals usuario.UsuarioID
                        join dato in _context.DatosExcel
                        on archivo.ArchivoID equals dato.ArchivoID
                        join area in _context.Areas
                        on dato.AreaID equals area.AreaID
                        where dato.Activo == true
                        select new ArchivoVista
                        {
                            ArchivoID = archivo.ArchivoID,
                            NombreArchivo = archivo.NombreArchivo,
                            AreaNombre = area.AreaNombre,
                            UsuarioNombre = usuario.UsuarioNombre,
                            FechaSubida = archivo.FechaSubida
                        }).ToList();

            return Page();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var archivo = _context.ArchivosExcel.FirstOrDefault(a => a.ArchivoID == id);

            if (archivo != null)
            {
                var datos = _context.DatosExcel
                    .Where(d => d.ArchivoID == id)
                    .ToList();

                _context.DatosExcel.RemoveRange(datos);
                _context.ArchivosExcel.Remove(archivo);

                _context.SaveChanges();
            }

            return RedirectToPage();
        }
    }
}