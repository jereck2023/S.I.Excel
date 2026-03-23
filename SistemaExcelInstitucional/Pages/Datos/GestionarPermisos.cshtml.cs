using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Datos
{
    public class GestionarPermisosModel : PageModel
    {
        private readonly AppDbContext _context;

        public GestionarPermisosModel(AppDbContext context)
        {
            _context = context;
        }

        public List<Area> Areas { get; set; }

        [BindProperty]
        public List<PermisoArchivo> Permisos { get; set; } = new();

        public int ArchivoID { get; set; }

        public IActionResult OnGet(int archivoId)
        {
            var usuarioID = HttpContext.Session.GetInt32("UsuarioID");

            // Buscamos al usuario logueado para saber a qué área pertenece
            var usuarioLogueado = _context.Usuarios.FirstOrDefault(u => u.UsuarioID == usuarioID);
            if (usuarioLogueado == null) return RedirectToPage("/Login/Login");

            var archivo = _context.ArchivosExcel.FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo == null) return RedirectToPage("/Datos/ListaExcels");
            if (archivo.UsuarioID != usuarioID) return RedirectToPage("/Datos/AccesoDenegado");

            ArchivoID = archivoId;

            // FILTRO DOBLE: 
            // 1. Filtro para excluir Administración del Sistema en la gestion de permisos
            // 2. Filtro para excluir el area del mismo usuario en la gestion de permisos
            Areas = _context.Areas
                .Where(a => a.AreaNombre != "Administración del Sistema" && a.AreaID != usuarioLogueado.AreaID)
                .ToList();

            foreach (var area in Areas)
            {
                var permiso = _context.PermisosArchivo
                    .FirstOrDefault(p => p.ArchivoID == archivoId && p.AreaID == area.AreaID);

                if (permiso == null)
                {
                    permiso = new PermisoArchivo
                    {
                        ArchivoID = archivoId,
                        AreaID = area.AreaID,
                        PuedeVer = false,
                        PuedeEditar = false,
                        PuedeDescargar = false
                    };
                }
                Permisos.Add(permiso);
            }
            return Page();
        }

        public IActionResult OnPost(int archivoId)
        {
            var usuarioID = HttpContext.Session.GetInt32("UsuarioID");

            var archivo = _context.ArchivosExcel
                .FirstOrDefault(a => a.ArchivoID == archivoId);

            if (archivo == null) return RedirectToPage("/Datos/ListaExcels");
            if (archivo.UsuarioID != usuarioID) return RedirectToPage("/Datos/AccesoDenegado");

            foreach (var permiso in Permisos)
            {
                var permisoBD = _context.PermisosArchivo
                    .FirstOrDefault(p => p.ArchivoID == archivoId && p.AreaID == permiso.AreaID);

                if (permisoBD == null)
                {
                    _context.PermisosArchivo.Add(permiso);
                }
                else
                {
                    permisoBD.PuedeVer = permiso.PuedeVer;
                    permisoBD.PuedeEditar = permiso.PuedeEditar;
                    permisoBD.PuedeDescargar = permiso.PuedeDescargar;
                }
            }

            _context.SaveChanges();
            return RedirectToPage("/Datos/ListaExcels");
        }
    }
}