using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaExcelInstitucional.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEncabezadosExcel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EncabezadosJSON",
                table: "ArchivosExcel",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EncabezadosJSON",
                table: "ArchivosExcel");
        }
    }
}
