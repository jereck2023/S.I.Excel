using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Admin.Usuarios
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _context;

        public IndexModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public string Buscar { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? AreaFiltro { get; set; }


        //public List<Usuario> Usuarios { get; set; }
        public List<dynamic> Usuarios { get; set; }

        public List<SelectListItem> Areas { get; set; }

        public IActionResult OnGet()
        {
            //Verificar sesión
            if (HttpContext.Session.GetString("Usuario") == null)
            {
                return RedirectToPage("/Login/Login");
            }

            //Verificar rol
            if (HttpContext.Session.GetString("Rol") != "Admin")
            {
                return RedirectToPage("/Datos/ListaExcels");
            }

            //Cargar Areas para el filtro
            Areas = _context.Areas
                .Select(a => new SelectListItem
                {
                    Value = a.AreaID.ToString(),
                    Text = a.AreaNombre
                }).ToList();

            var query = from u in _context.Usuarios
                        join a in _context.Areas
                        on u.AreaID equals a.AreaID
                        select new
                        {
                            u.UsuarioID,
                            u.UsuarioNombre,
                            u.UsuarioLogin,
                            AreaNombre = a.AreaNombre,
                            u.AreaID,
                            u.Rol,
                            u.Activo
                        };

            //Filtro por búsqueda
            if (!string.IsNullOrEmpty(Buscar))
            {
                query = query.Where(u =>
                    u.UsuarioNombre.Contains(Buscar) ||
                    u.UsuarioLogin.Contains(Buscar));
            }

            //Filtro por área
            if (AreaFiltro.HasValue)
            {
                query = query.Where(u => u.AreaID == AreaFiltro);
            }

            Usuarios = query.ToList<dynamic>();

            return Page();
        }
        public IActionResult OnPostResetPassword(int id)
        {
            var usuario = _context.Usuarios.FirstOrDefault(u => u.UsuarioID == id);

            if (usuario == null)
            {
                return RedirectToPage();
            }

            // Evitar que el admin se resetee a sí mismo (opcional pero recomendado)
            var usuarioActual = HttpContext.Session.GetInt32("UsuarioID");
            if (usuarioActual == id)
            {
                return RedirectToPage();
            }

            // Contraseña institucional
            usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword("UEFSA2026");

            // Forzar cambio al iniciar sesión
            usuario.PasswordChangeRequired = true;

            _context.SaveChanges();

            return RedirectToPage();
        }
    }
}