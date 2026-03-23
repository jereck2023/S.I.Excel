using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;

namespace SistemaExcelInstitucional.Pages.Login
{
    public class CambiarPasswordModel : PageModel
    {
        private readonly AppDbContext _context;

        public CambiarPasswordModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public string NuevaPassword { get; set; }

        [BindProperty]
        public string ConfirmarPassword { get; set; }

        public string Mensaje { get; set; }

        public IActionResult OnGet()
        {
            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            if (HttpContext.Session.GetInt32("UsuarioID") == null)
            {
                return RedirectToPage("/Login/Login");
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            var usuarioID = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioID == null)
            {
                return RedirectToPage("/Login/Login");
            }

            if (NuevaPassword != ConfirmarPassword)
            {
                Mensaje = "Las contraseñas no coinciden";
                return Page();
            }

            var usuario = _context.Usuarios.FirstOrDefault(u => u.UsuarioID == usuarioID);

            if (usuario == null)
            {
                return RedirectToPage("/Login/Login");
            }

            //usuario.PasswordHash = NuevaPassword;
            usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(NuevaPassword);
            usuario.PasswordChangeRequired = false;

            _context.SaveChanges();

            HttpContext.Session.Clear();

            return RedirectToPage("/Login/Login");
        }
    }
}