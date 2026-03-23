using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;

namespace SistemaExcelInstitucional.Pages.Datos
{
    public class BloqueadoModel : PageModel
    {
        private readonly AppDbContext _context;

        public BloqueadoModel(AppDbContext context)
        {
            _context = context;
        }

        public string NombreArchivo { get; set; }
        public string UsuarioEditando { get; set; }
        public DateTime? FechaEdicion { get; set; }

        public void OnGet(int archivoId)
        {
            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo == null)
                return;

            NombreArchivo = archivo.NombreArchivo;
            FechaEdicion = archivo.FechaEdicion;

            if (archivo.UsuarioEditandoID != null)
            {
                var usuario = _context.Usuarios
                    .FirstOrDefault(u => u.UsuarioID == archivo.UsuarioEditandoID);

                if (usuario != null)
                    UsuarioEditando = usuario.UsuarioNombre;
            }
        }
    }
}