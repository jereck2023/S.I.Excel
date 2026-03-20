using Microsoft.AspNetCore.Mvc;
using SistemaExcelInstitucional.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _context;
    public int TotalAreas { get; set; }
    public IndexModel(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult OnGet()
    {
        Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
        Response.Headers["Pragma"] = "no-cache";
        Response.Headers["Expires"] = "0";

        //Verificar Sesion
        if (HttpContext.Session.GetString("Usuario") == null)
        {
            return RedirectToPage("/Login/Login");
        }

        //Verificar rol
        var rol = HttpContext.Session.GetString("Rol");

        if (rol != "Admin")
        {
           return RedirectToPage("/Datos/ListaExcels");
        }

        //Si es admin, mostrar areas
        TotalAreas = _context.Areas.Count();

        return Page();
    }

}