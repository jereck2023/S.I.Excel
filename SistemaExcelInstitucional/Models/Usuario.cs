namespace SistemaExcelInstitucional.Models
{
    public class Usuario
    {
        public int UsuarioID { get; set; }
        public string UsuarioNombre { get; set; }
        public string UsuarioLogin { get; set; }
        public string PasswordHash { get; set; }
        public int AreaID { get; set; }
        public string Rol { get; set; }
        public bool Activo { get; set; }
        public bool PasswordChangeRequired { get; set; }
    }
}