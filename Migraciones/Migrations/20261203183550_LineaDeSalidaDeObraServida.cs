using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class LineaDeSalidaDeObraServida : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SERVIDA",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                type: "BIT",
                nullable: false,
                defaultValue: false);

            // hasta ahora una línea estaba servida si tenía fecha de salida; desde ahora la fecha puede ser la prevista de una pendiente
            migrationBuilder.Sql("UPDATE LOGISTICA.SALIDAOBRA_LINEA SET SERVIDA = 1 WHERE SERVIDA_EL IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SERVIDA",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA");
        }
    }
}
