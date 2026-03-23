using System;
using System.ComponentModel.DataAnnotations;

namespace SistemaExcelInstitucional.Models
{
    public class HistorialCambios
    {
        [Key]
        public int CambioID { get; set; }
        public int? DatoID { get; set; }
        public int UsuarioID { get; set; }
        public string? CampoModificado { get; set; }

        public int ColumnaIndice { get; set; }

        public string? ValorAnterior { get; set; }
        public string? ValorNuevo { get; set; }
        public DateTime FechaCambio { get; set; }
        public int ArchivoID { get; set; }
    }
}