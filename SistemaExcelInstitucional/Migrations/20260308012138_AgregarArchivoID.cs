using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaExcelInstitucional.Migrations
{
    /// <inheritdoc />
    public partial class AgregarArchivoID : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ArchivoID",
                table: "DatosExcel",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArchivoID",
                table: "DatosExcel");
        }
    }
}
