using System.ComponentModel.DataAnnotations;

namespace SistemaExcelInstitucional.Models
{
    public class ArchivoExcel
    {
        [Key]
        public int ArchivoID { get; set; }

        public string NombreArchivo { get; set; }

        public DateTime FechaSubida { get; set; }

        public int UsuarioID { get; set; }

        //Aqui iran los encabezados del Excel
        public string EncabezadosJSON { get; set; }
        //Concurrencia
        public bool? EnEdicion { get; set; }

        public int? UsuarioEditandoID { get; set; }

        public DateTime? FechaEdicion { get; set; }
    }
}