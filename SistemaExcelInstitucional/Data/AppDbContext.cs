using Microsoft.EntityFrameworkCore;
using SistemaExcelInstitucional.Models;

namespace SistemaExcelInstitucional.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        //conectar tablas con Entity Framework Core
        public DbSet<Area> Areas { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<DatosExcel> DatosExcel { get; set; }
        public DbSet<ArchivoExcel> ArchivosExcel { get; set; }
        public DbSet<HistorialCambios> HistorialCambios { get; set; }
        public DbSet<PermisoArchivo> PermisosArchivo { get; set; }
    }
}