using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Admin.Areas
{
    public class EditarAreaModel : PageModel
    {
        private readonly AppDbContext _context;

        public EditarAreaModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Area AreaEditar { get; set; }

        public string Mensaje { get; set; }

        public IActionResult OnGet(int id)
        {
            AreaEditar = _context.Areas.FirstOrDefault(a => a.AreaID == id);

            if (AreaEditar == null)
            {
                return RedirectToPage("Index");
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            var nombreNormalizado = AreaEditar.AreaNombre.Trim().ToLower();

            var existe = _context.Areas
                .Any(a => a.AreaNombre.ToLower() == nombreNormalizado
                       && a.AreaID != AreaEditar.AreaID);

            if (existe)
            {
                Mensaje = "Ya existe un área con ese nombre.";
                return Page();
            }

            var areaBD = _context.Areas.FirstOrDefault(a => a.AreaID == AreaEditar.AreaID);

            if (areaBD == null)
            {
                return RedirectToPage("Index");
            }

            areaBD.AreaNombre = AreaEditar.AreaNombre.Trim();

            _context.SaveChanges();

            return RedirectToPage("Index");
        }
    }
}