using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaExcelInstitucional.Migrations
{
    /// <inheritdoc />
    public partial class PermitirDatoIDNull : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PasswordChangeRequired",
                table: "Usuarios",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Activo",
                table: "DatosExcel",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnEdicion",
                table: "ArchivosExcel",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEdicion",
                table: "ArchivosExcel",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UsuarioEditandoID",
                table: "ArchivosExcel",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HistorialCambios",
                columns: table => new
                {
                    CambioID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DatoID = table.Column<int>(type: "int", nullable: true),
                    UsuarioID = table.Column<int>(type: "int", nullable: false),
                    CampoModificado = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ColumnaIndice = table.Column<int>(type: "int", nullable: false),
                    ValorAnterior = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValorNuevo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCambio = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialCambios", x => x.CambioID);
                });

            migrationBuilder.CreateTable(
                name: "PermisosArchivo",
                columns: table => new
                {
                    PermisoID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ArchivoID = table.Column<int>(type: "int", nullable: false),
                    AreaID = table.Column<int>(type: "int", nullable: false),
                    PuedeVer = table.Column<bool>(type: "bit", nullable: false),
                    PuedeEditar = table.Column<bool>(type: "bit", nullable: false),
                    PuedeDescargar = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermisosArchivo", x => x.PermisoID);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HistorialCambios");

            migrationBuilder.DropTable(
                name: "PermisosArchivo");

            migrationBuilder.DropColumn(
                name: "PasswordChangeRequired",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "Activo",
                table: "DatosExcel");

            migrationBuilder.DropColumn(
                name: "EnEdicion",
                table: "ArchivosExcel");

            migrationBuilder.DropColumn(
                name: "FechaEdicion",
                table: "ArchivosExcel");

            migrationBuilder.DropColumn(
                name: "UsuarioEditandoID",
                table: "ArchivosExcel");
        }
    }
}
