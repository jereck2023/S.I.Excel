using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Admin.Areas
{
    public class CrearAreaModel : PageModel
    {
        private readonly AppDbContext _context;

        public CrearAreaModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Area NuevaArea { get; set; }

        public string Mensaje { get; set; }

        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetString("Rol") != "Admin")
            {
                return RedirectToPage("/Datos/ListaExcels");
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            //Validar duplicado
            var existe = _context.Areas
                .Any(a => a.AreaNombre == NuevaArea.AreaNombre);

            if (existe)
            {
                Mensaje = "El área ya existe.";
                return Page();
            }

            _context.Areas.Add(NuevaArea);
            _context.SaveChanges();

            return RedirectToPage("Index");
        }
    }
}