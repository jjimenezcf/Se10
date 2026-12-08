using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class AutorizacionesDelModelo233 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AUTORIZACIONES",
                schema: "GUARDERIA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_SOCIEDAD = table.Column<int>(type: "INT", nullable: false),
                    TIPO_AUTORIZACION = table.Column<string>(type: "VARCHAR(30)", nullable: false),
                    AUTORIZACION = table.Column<string>(type: "VARCHAR(50)", nullable: true),
                    CCAA = table.Column<string>(type: "VARCHAR(30)", nullable: true),
                    FECHA_FIN = table.Column<DateTime>(type: "DATE", nullable: true),
                    NIF_TITULAR = table.Column<string>(type: "VARCHAR(20)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AUTORIZACIONES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_AUTORIZACIONES_ID_SOCIEDAD",
                        column: x => x.ID_SOCIEDAD,
                        principalSchema: "TERCEROS",
                        principalTable: "SOCIEDAD",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "I_AUTORIZACIONES_ID_SOCIEDAD",
                schema: "GUARDERIA",
                table: "AUTORIZACIONES",
                column: "ID_SOCIEDAD",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AUTORIZACIONES",
                schema: "GUARDERIA");
        }
    }
}
