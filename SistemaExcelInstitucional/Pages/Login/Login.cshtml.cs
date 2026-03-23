using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Login
{
    public class LoginModel : PageModel
    {
        private readonly AppDbContext _context;

        public LoginModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public string UsuarioLogin { get; set; }

        [BindProperty]
        public string Password { get; set; }

        public string Mensaje { get; set; }

        public IActionResult OnGet()
        {
            //if (HttpContext.Session.GetString("Usuario") != null)
            if (HttpContext.Session.GetInt32("UsuarioID") != null)
            {
                var usuarioID = HttpContext.Session.GetInt32("UsuarioID");

                var usuario = _context.Usuarios
                    .FirstOrDefault(u => u.UsuarioID == usuarioID);

                //Si el usuario aún debe cambiar contraseña, forzarlo a esa página
                if (usuario != null && usuario.PasswordChangeRequired)
                {
                    return RedirectToPage("/Login/CambiarPassword");
                }

                var rol = HttpContext.Session.GetString("Rol");

                if (rol == "Admin")
                {
                    return RedirectToPage("/Admin/Index");
                }
                else
                {
                    return RedirectToPage("/Datos/ListaExcels");
                }
            }

            // Evitar cache del navegador
            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            return Page();
        }

        public IActionResult OnPost()
        {
            //var usuario = _context.Usuarios
            //    .FirstOrDefault(u => u.UsuarioLogin == UsuarioLogin
            //                      && u.PasswordHash == Password
            //                      && u.Activo);

            //Ahora buscamos solo por login y estado activo
            //La verificación de contraseña se hace después (por hash)
            var usuario = _context.Usuarios
                    .FirstOrDefault(u => u.UsuarioLogin == UsuarioLogin && u.Activo);

            //if (usuario == null || !BCrypt.Net.BCrypt.Verify(Password, usuario.PasswordHash))
            //{
            //    Mensaje = "Usuario o contraseña incorrectos";
            //    return Page();
            //}

            if (usuario == null)
            {
                Mensaje = "Usuario o contraseña incorrectos";
                return Page();
            }

            bool passwordCorrecto = false;

            //Detectar si la contraseña almacenada ya es hash BCrypt
            if (usuario.PasswordHash.StartsWith("$2"))
            {
                //Verificación normal con BCrypt
                passwordCorrecto = BCrypt.Net.BCrypt.Verify(Password, usuario.PasswordHash);
            }
            else
            {
                //Compatibilidad con contraseñas antiguas en texto plano
                if (usuario.PasswordHash == Password)
                {
                    passwordCorrecto = true;

                    //Migración automática: convertir a hash BCrypt
                    usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password);
                    _context.SaveChanges();
                }
            }

            if (!passwordCorrecto)
            {
                Mensaje = "Usuario o contraseña incorrectos";
                return Page();
            }

            //Si el usuario debe cambiar contraseña (primera vez)
            if (usuario.PasswordChangeRequired)
            {
                HttpContext.Session.SetInt32("UsuarioID", usuario.UsuarioID);
                return RedirectToPage("/Login/CambiarPassword");
            }

            //Guardar en sesion
            HttpContext.Session.SetString("Usuario", usuario.UsuarioLogin);
            HttpContext.Session.SetString("Rol", usuario.Rol);
            HttpContext.Session.SetInt32("AreaID", usuario.AreaID);
            HttpContext.Session.SetInt32("UsuarioID", usuario.UsuarioID);
            //return RedirectToPage("/Index");

            //Redirigir segun rol
            if (usuario.Rol == "Admin")
            {
                return RedirectToPage("/Admin/Index");
            }
            else
            {
                return RedirectToPage("/Datos/ListaExcels");
            }
        }
    }
}