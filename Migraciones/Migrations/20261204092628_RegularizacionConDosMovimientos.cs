using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class RegularizacionConDosMovimientos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA",
                type: "INT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ID_SEGUNDO_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA",
                type: "INT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "I_REGULARIZACION_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA",
                column: "ID_MOVIMIENTO");

            migrationBuilder.CreateIndex(
                name: "I_REGULARIZACION_LINEA_ID_SEGUNDO_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA",
                column: "ID_SEGUNDO_MOVIMIENTO");

            migrationBuilder.CreateIndex(
                name: "I_ALMACEN_MOVIMIENTO_ID_LINEA_INVENTARIO",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO",
                column: "ID_LINEA_INVENTARIO");

            migrationBuilder.AddForeignKey(
                name: "FK_ALMACEN_MOVIMIENTO_ID_LINEA_INVENTARIO",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO",
                column: "ID_LINEA_INVENTARIO",
                principalSchema: "LOGISTICA",
                principalTable: "REGULARIZACION_LINEA",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_REGULARIZACION_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA",
                column: "ID_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_REGULARIZACION_LINEA_ID_SEGUNDO_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA",
                column: "ID_SEGUNDO_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            // coherencia (ver IDosMovimientosDeAlmacen): el primero es el de cantidad (o el ajuste de precio si es el único) y el segundo el
            // ajuste de precio cuando la línea generó los dos
            migrationBuilder.Sql(@"UPDATE L SET L.ID_MOVIMIENTO = (SELECT TOP 1 M.ID FROM LOGISTICA.ALMACEN_MOVIMIENTO M JOIN LOGISTICA.ALMACEN_TIPO_MOVIMIENTO T ON T.ID = M.ID_TIPO_MOVIMIENTO
                                       WHERE M.ID_LINEA_INVENTARIO = L.ID ORDER BY CASE WHEN T.CLASE = 'Ajuste' THEN 1 ELSE 0 END, M.ID)
                                   FROM LOGISTICA.REGULARIZACION_LINEA L");
            migrationBuilder.Sql(@"UPDATE L SET L.ID_SEGUNDO_MOVIMIENTO = M.ID FROM LOGISTICA.REGULARIZACION_LINEA L
                                   JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_INVENTARIO = L.ID AND M.ID <> L.ID_MOVIMIENTO");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ALMACEN_MOVIMIENTO_ID_LINEA_INVENTARIO",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO");

            migrationBuilder.DropForeignKey(
                name: "FK_REGULARIZACION_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA");

            migrationBuilder.DropForeignKey(
                name: "FK_REGULARIZACION_LINEA_ID_SEGUNDO_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA");

            migrationBuilder.DropIndex(
                name: "I_REGULARIZACION_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA");

            migrationBuilder.DropIndex(
                name: "I_REGULARIZACION_LINEA_ID_SEGUNDO_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA");

            migrationBuilder.DropIndex(
                name: "I_ALMACEN_MOVIMIENTO_ID_LINEA_INVENTARIO",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO");

            migrationBuilder.DropColumn(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA");

            migrationBuilder.DropColumn(
                name: "ID_SEGUNDO_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "REGULARIZACION_LINEA");
        }
    }
}
