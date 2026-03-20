using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Admin.Usuarios
{
    public class CrearUsuarioModel : PageModel
    {
        private readonly AppDbContext _context;

        public CrearUsuarioModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Usuario NuevoUsuario { get; set; }

        public List<SelectListItem> Areas { get; set; }

        public List<SelectListItem> Roles { get; set; }

        public void OnGet()
        {
            //Cargar Areas
            Areas = _context.Areas
                .Select(a => new SelectListItem
                {
                    Value = a.AreaID.ToString(),
                    Text = a.AreaNombre
                }).ToList();

            //Roles disponibles
            Roles = new List<SelectListItem>
            {
                new SelectListItem { Value = "Usuario", Text = "Usuario" },
                new SelectListItem { Value = "Admin", Text = "Admin" }
            };
        }

        public IActionResult OnPost()
        {
            //Recargar listas
            Areas = _context.Areas
                .Select(a => new SelectListItem
                {
                    Value = a.AreaID.ToString(),
                    Text = a.AreaNombre
                }).ToList();

            Roles = new List<SelectListItem>
                {
                new SelectListItem { Value = "Usuario", Text = "Usuario" },
                new SelectListItem { Value = "Admin", Text = "Admin" }
                };

            //Validar login duplicado
            var loginExiste = _context.Usuarios
                .Any(u => u.UsuarioLogin == NuevoUsuario.UsuarioLogin);

            if (loginExiste)
            {
                ModelState.AddModelError("", "El login ya existe.");
                return Page();
            }

            //Contraseña institucional inicial
            NuevoUsuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword("UEFSA2026");
            NuevoUsuario.Activo = true;
            NuevoUsuario.PasswordChangeRequired = true;

            _context.Usuarios.Add(NuevoUsuario);
            _context.SaveChanges();

            return RedirectToPage("Index");
        }
    }
}