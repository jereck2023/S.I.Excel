using System.ComponentModel.DataAnnotations;

namespace SistemaExcelInstitucional.Models
{
    public class PermisoArchivo
    {
        [Key]
        public int PermisoID { get; set; }
        public int ArchivoID { get; set; }
        public int AreaID { get; set; }
        public bool PuedeVer { get; set; }
        public bool PuedeEditar { get; set; }
        public bool PuedeDescargar { get; set; }
    }
}