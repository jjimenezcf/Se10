using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class LineaDeSalidaDeObraSinServidaNiEntregarEl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ENTREGAR_EL",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA");

            migrationBuilder.DropColumn(
                name: "SERVIDA",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ENTREGAR_EL",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                type: "DATETIME2(7)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SERVIDA",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                type: "BIT",
                nullable: false,
                defaultValue: false);
        }
    }
}
