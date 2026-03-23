using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaExcelInstitucional.Data;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Pages.Datos
{
    public class ListaExcelsModel : PageModel
    {
        private readonly AppDbContext _context;

        public ListaExcelsModel(AppDbContext context)
        {
            _context = context;
        }

        public JsonResult OnGetEstadoEdicion()
        {
            var archivos = _context.ArchivosExcel
                .Select(a => new {
                    a.ArchivoID,
                    a.EnEdicion,
                    a.UsuarioEditandoID
                })
                .ToList();

            var usuarios = _context.Usuarios.ToList();
            var areas = _context.Areas.ToList();

            var resultado = archivos.Select(a =>
            {
                string nombre = null;

                if (a.EnEdicion == true && a.UsuarioEditandoID != null)
                {
                    var user = usuarios.FirstOrDefault(u => u.UsuarioID == a.UsuarioEditandoID);
                    if (user != null)
                    {
                        var area = areas.FirstOrDefault(ar => ar.AreaID == user.AreaID);
                        nombre = user.UsuarioNombre + " (" + area?.AreaNombre + ")";
                    }
                }

                return new
                {
                    a.ArchivoID,
                    EnEdicion = a.EnEdicion,
                    UsuarioEditando = nombre
                };
            });

            return new JsonResult(resultado);
        }

        public List<ArchivoVista> ArchivosPropios { get; set; }
        public List<ArchivoVista> ArchivosCompartidos { get; set; }

        public void OnGet()
        {
            var areaUsuario = HttpContext.Session.GetInt32("AreaID");

            var archivos = (from archivo in _context.ArchivosExcel
                            join permiso in _context.PermisosArchivo
                            on archivo.ArchivoID equals permiso.ArchivoID
                            join usuario in _context.Usuarios
                            on archivo.UsuarioID equals usuario.UsuarioID
                            join area in _context.Areas
                            on usuario.AreaID equals area.AreaID
                            where permiso.AreaID == areaUsuario && permiso.PuedeVer
                            orderby archivo.FechaSubida descending
                            select new ArchivoVista
                            {
                                ArchivoID = archivo.ArchivoID,
                                NombreArchivo = archivo.NombreArchivo,
                                FechaSubida = archivo.FechaSubida,
                                NombreUsuario = usuario.UsuarioNombre,
                                NombreArea = area.AreaNombre,
                                UsuarioID = archivo.UsuarioID,
                                AreaID = usuario.AreaID,
                                EnEdicion = archivo.EnEdicion,
                                UsuarioEditandoID = archivo.UsuarioEditandoID
                            }).ToList();

            // Obtener nombres de usuarios que están editando
            var usuarios = _context.Usuarios.ToList();

            //foreach (var a in archivos)
            //{
            //    if (a.EnEdicion == true && a.UsuarioEditandoID != null)
            //    {
            //        a.UsuarioEditando = usuarios
            //            .FirstOrDefault(u => u.UsuarioID == a.UsuarioEditandoID)?.UsuarioNombre;
            //    }
            //}

            foreach (var a in archivos)
            {
                if (a.EnEdicion == true && a.UsuarioEditandoID != null)
                {
                    var user = usuarios.FirstOrDefault(u => u.UsuarioID == a.UsuarioEditandoID);

                    if (user != null)
                    {
                        var area = _context.Areas.FirstOrDefault(ar => ar.AreaID == user.AreaID);
                        a.UsuarioEditando = user.UsuarioNombre + " (" + area?.AreaNombre + ")";
                    }
                }
            }

            ArchivosPropios = archivos
                .Where(a => a.AreaID == areaUsuario)
                .ToList();

            ArchivosCompartidos = archivos
                .Where(a => a.AreaID != areaUsuario)
                .ToList();

            ViewData["AreaUsuario"] = areaUsuario;
        }
    }

    public class ArchivoVista
    {
        public int ArchivoID { get; set; }
        public string NombreArchivo { get; set; }
        public DateTime FechaSubida { get; set; }

        public string NombreUsuario { get; set; }
        public string NombreArea { get; set; }

        public int UsuarioID { get; set; }
        public int AreaID { get; set; }

        public bool? EnEdicion { get; set; }
        public int? UsuarioEditandoID { get; set; }
        public string UsuarioEditando { get; set; }
    }

}