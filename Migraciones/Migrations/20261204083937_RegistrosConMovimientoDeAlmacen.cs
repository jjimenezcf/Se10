using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class RegistrosConMovimientoDeAlmacen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE",
                type: "INT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_RECEPCION",
                type: "INT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_DEVOLUCION",
                type: "INT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONVENTA_LINEA",
                type: "INT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_SOBRANTE_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE",
                column: "ID_MOVIMIENTO");

            migrationBuilder.CreateIndex(
                name: "I_PEDIDO_LINEA_RECEPCION_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_RECEPCION",
                column: "ID_MOVIMIENTO");

            migrationBuilder.CreateIndex(
                name: "I_PEDIDO_LINEA_DEVOLUCION_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_DEVOLUCION",
                column: "ID_MOVIMIENTO");

            migrationBuilder.CreateIndex(
                name: "I_DEVOLUCIONVENTA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONVENTA_LINEA",
                column: "ID_MOVIMIENTO");

            migrationBuilder.AddForeignKey(
                name: "FK_DEVOLUCIONVENTA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONVENTA_LINEA",
                column: "ID_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PEDIDO_LINEA_DEVOLUCION_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_DEVOLUCION",
                column: "ID_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PEDIDO_LINEA_RECEPCION_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_RECEPCION",
                column: "ID_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SALIDAOBRA_SOBRANTE_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE",
                column: "ID_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            // coherencia: cada registro apunta al movimiento que ya le apuntaba a él (ver IMovimientoDeAlmacen). La entrada de una entrega
            // es la que no es de una devolución (la salida de una devolución de compra lleva también la entrega devuelta)
            migrationBuilder.Sql(@"UPDATE R SET R.ID_MOVIMIENTO = M.ID FROM LOGISTICA.PEDIDO_LINEA_RECEPCION R JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_RECEPCION = R.ID AND M.ID_LINEA_DEVOLUCION IS NULL");
            migrationBuilder.Sql(@"UPDATE D SET D.ID_MOVIMIENTO = M.ID FROM LOGISTICA.PEDIDO_LINEA_DEVOLUCION D JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_DEVOLUCION = D.ID");
            migrationBuilder.Sql(@"UPDATE L SET L.ID_MOVIMIENTO = M.ID FROM LOGISTICA.DEVOLUCIONVENTA_LINEA L JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_DEVOLUCION_VENTA = L.ID");
            migrationBuilder.Sql(@"UPDATE S SET S.ID_MOVIMIENTO = M.ID FROM LOGISTICA.SALIDAOBRA_SOBRANTE S JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_SOBRANTE_OBRA = S.ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DEVOLUCIONVENTA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONVENTA_LINEA");

            migrationBuilder.DropForeignKey(
                name: "FK_PEDIDO_LINEA_DEVOLUCION_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_DEVOLUCION");

            migrationBuilder.DropForeignKey(
                name: "FK_PEDIDO_LINEA_RECEPCION_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_RECEPCION");

            migrationBuilder.DropForeignKey(
                name: "FK_SALIDAOBRA_SOBRANTE_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE");

            migrationBuilder.DropIndex(
                name: "I_SALIDAOBRA_SOBRANTE_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE");

            migrationBuilder.DropIndex(
                name: "I_PEDIDO_LINEA_RECEPCION_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_RECEPCION");

            migrationBuilder.DropIndex(
                name: "I_PEDIDO_LINEA_DEVOLUCION_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_DEVOLUCION");

            migrationBuilder.DropIndex(
                name: "I_DEVOLUCIONVENTA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONVENTA_LINEA");

            migrationBuilder.DropColumn(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE");

            migrationBuilder.DropColumn(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_RECEPCION");

            migrationBuilder.DropColumn(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "PEDIDO_LINEA_DEVOLUCION");

            migrationBuilder.DropColumn(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONVENTA_LINEA");
        }
    }
}
