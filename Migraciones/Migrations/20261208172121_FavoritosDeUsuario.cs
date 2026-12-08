using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class FavoritosDeUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FAVORITOS",
                schema: "NEGOCIO",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_USUARIO = table.Column<int>(type: "INT", nullable: false),
                    ID_NEGOCIO = table.Column<int>(type: "INT", nullable: false),
                    ID_ELEMENTO = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FAVORITOS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_FAVORITOS_ID_NEGOCIO",
                        column: x => x.ID_NEGOCIO,
                        principalSchema: "NEGOCIO",
                        principalTable: "NEGOCIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FAVORITOS_ID_USUARIO",
                        column: x => x.ID_USUARIO,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "I_FAVORITOS_ID_NEGOCIO",
                schema: "NEGOCIO",
                table: "FAVORITOS",
                column: "ID_NEGOCIO");

            migrationBuilder.CreateIndex(
                name: "I_FAVORITOS_ID_USUARIO",
                schema: "NEGOCIO",
                table: "FAVORITOS",
                column: "ID_USUARIO");

            migrationBuilder.CreateIndex(
                name: "I_FAVORITOS_ID_USUARIO_ID_NEGOCIO_ID_ELEMENTO",
                schema: "NEGOCIO",
                table: "FAVORITOS",
                columns: new[] { "ID_USUARIO", "ID_NEGOCIO", "ID_ELEMENTO" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FAVORITOS",
                schema: "NEGOCIO");
        }
    }
}
