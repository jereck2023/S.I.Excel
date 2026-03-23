using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Admin.Areas
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _context;

        public IndexModel(AppDbContext context)
        {
            _context = context;
        }

        public List<Area> Areas { get; set; }

        public Dictionary<int, int> UsuariosPorArea { get; set; }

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

            Areas = _context.Areas.ToList();

            UsuariosPorArea = _context.Usuarios
                .Where(u => u.Activo) //Con esto solo contaré los usuarios activos
                .GroupBy(u => u.AreaID)
                .ToDictionary(g => g.Key, g => g.Count());

            return Page();
        }
    }
}