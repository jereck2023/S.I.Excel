using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Admin.Usuarios
{
    public class EditarUsuarioModel : PageModel
    {
        private readonly AppDbContext _context;

        public EditarUsuarioModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Usuario UsuarioEditar { get; set; }

        public List<SelectListItem> Areas { get; set; }

        public List<SelectListItem> Roles { get; set; }

        public IActionResult OnGet(int id)
        {
            UsuarioEditar = _context.Usuarios.FirstOrDefault(u => u.UsuarioID == id);

            if (UsuarioEditar == null)
            {
                return RedirectToPage("Index");
            }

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

            return Page();
        }

        public IActionResult OnPost()
        {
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

            var usuarioBD = _context.Usuarios.FirstOrDefault(u => u.UsuarioID == UsuarioEditar.UsuarioID);

            if (usuarioBD == null)
            {
                return RedirectToPage("Index");
            }

            usuarioBD.UsuarioNombre = UsuarioEditar.UsuarioNombre;
            usuarioBD.UsuarioLogin = UsuarioEditar.UsuarioLogin;
            usuarioBD.AreaID = UsuarioEditar.AreaID;
            usuarioBD.Rol = UsuarioEditar.Rol;
            usuarioBD.Activo = UsuarioEditar.Activo;

            var loginExiste = _context.Usuarios
            .Any(u => u.UsuarioLogin == UsuarioEditar.UsuarioLogin
            && u.UsuarioID != UsuarioEditar.UsuarioID);

            if (loginExiste)
            {
                ModelState.AddModelError("", "El login ya existe.");
                return Page();
            }

            _context.SaveChanges();

            return RedirectToPage("Index");
        }
    }
}