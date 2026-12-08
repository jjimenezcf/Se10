using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class Modelo233DeGuarderias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MODELO_233",
                schema: "GUARDERIA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_SOCIEDAD = table.Column<int>(type: "INT", nullable: false),
                    EJERCICIO = table.Column<int>(type: "INT", nullable: false),
                    ID_ARCHIVO = table.Column<int>(type: "INT", nullable: true),
                    ID_JUSTIFICANTE = table.Column<int>(type: "INT", nullable: true),
                    CSV = table.Column<string>(type: "VARCHAR(50)", nullable: true),
                    ID_CREADOR = table.Column<int>(type: "INT", nullable: false),
                    FECCRE = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false),
                    ID_MODIFICADOR = table.Column<int>(type: "INT", nullable: true),
                    FECMOD = table.Column<DateTime>(type: "DATETIME2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MODELO_233", x => x.ID);
                    table.UniqueConstraint("AK_MODELO_233_ID_SOCIEDAD_EJERCICIO", x => new { x.ID_SOCIEDAD, x.EJERCICIO });
                    table.ForeignKey(
                        name: "FK_MODELO_233_ID_ARCHIVO",
                        column: x => x.ID_ARCHIVO,
                        principalSchema: "SISDOC",
                        principalTable: "ARCHIVO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MODELO_233_ID_CREADOR",
                        column: x => x.ID_CREADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MODELO_233_ID_JUSTIFICANTE",
                        column: x => x.ID_JUSTIFICANTE,
                        principalSchema: "SISDOC",
                        principalTable: "ARCHIVO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MODELO_233_ID_MODIFICADOR",
                        column: x => x.ID_MODIFICADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MODELO_233_ID_SOCIEDAD",
                        column: x => x.ID_SOCIEDAD,
                        principalSchema: "TERCEROS",
                        principalTable: "SOCIEDAD",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MODELO_233_FACTURA",
                schema: "GUARDERIA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_MODELO_233 = table.Column<int>(type: "INT", nullable: false),
                    ID_FACTURA_EMT = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MODELO_233_FACTURA", x => x.ID);
                    table.UniqueConstraint("AK_MODELO_233_FACTURA_ID_MODELO_233_ID_FACTURA_EMT", x => new { x.ID_MODELO_233, x.ID_FACTURA_EMT });
                    table.ForeignKey(
                        name: "FK_MODELO_233_FACTURA_ID_FACTURA_EMT",
                        column: x => x.ID_FACTURA_EMT,
                        principalSchema: "VENTA",
                        principalTable: "FACTURA_EMT",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MODELO_233_FACTURA_ID_MODELO_233",
                        column: x => x.ID_MODELO_233,
                        principalSchema: "GUARDERIA",
                        principalTable: "MODELO_233",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "I_MODELO_233_ID_ARCHIVO",
                schema: "GUARDERIA",
                table: "MODELO_233",
                column: "ID_ARCHIVO");

            migrationBuilder.CreateIndex(
                name: "I_MODELO_233_ID_CREADOR",
                schema: "GUARDERIA",
                table: "MODELO_233",
                column: "ID_CREADOR");

            migrationBuilder.CreateIndex(
                name: "I_MODELO_233_ID_JUSTIFICANTE",
                schema: "GUARDERIA",
                table: "MODELO_233",
                column: "ID_JUSTIFICANTE");

            migrationBuilder.CreateIndex(
                name: "I_MODELO_233_ID_MODIFICADOR",
                schema: "GUARDERIA",
                table: "MODELO_233",
                column: "ID_MODIFICADOR");

            migrationBuilder.CreateIndex(
                name: "I_MODELO_233_ID_SOCIEDAD",
                schema: "GUARDERIA",
                table: "MODELO_233",
                column: "ID_SOCIEDAD");

            migrationBuilder.CreateIndex(
                name: "I_MODELO_233_FACTURA_ID_FACTURA_EMT",
                schema: "GUARDERIA",
                table: "MODELO_233_FACTURA",
                column: "ID_FACTURA_EMT");

            migrationBuilder.CreateIndex(
                name: "I_MODELO_233_FACTURA_ID_MODELO_233",
                schema: "GUARDERIA",
                table: "MODELO_233_FACTURA",
                column: "ID_MODELO_233");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MODELO_233_FACTURA",
                schema: "GUARDERIA");

            migrationBuilder.DropTable(
                name: "MODELO_233",
                schema: "GUARDERIA");
        }
    }
}
