using System.ComponentModel.DataAnnotations;

namespace SistemaExcelInstitucional.Models
{
    public class DatosExcel
    {
        [Key]
        public int DatoID { get; set; }

        public int ArchivoID { get; set; }

        public int AreaID { get; set; }

        public DateTime FechaCarga { get; set; }

        public int UsuarioID { get; set; }

        public string ContenidoJSON { get; set; }
        public bool Activo { get; set; } = true;
    }
}
