using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class LineasConMovimientoDeAlmacen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "VENTA_LINEA",
                type: "INT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                type: "INT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONOBRA_LINEA",
                type: "INT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "I_VENTA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "VENTA_LINEA",
                column: "ID_MOVIMIENTO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                column: "ID_MOVIMIENTO");

            migrationBuilder.CreateIndex(
                name: "I_DEVOLUCIONOBRA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONOBRA_LINEA",
                column: "ID_MOVIMIENTO");

            migrationBuilder.AddForeignKey(
                name: "FK_DEVOLUCIONOBRA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONOBRA_LINEA",
                column: "ID_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SALIDAOBRA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                column: "ID_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VENTA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "VENTA_LINEA",
                column: "ID_MOVIMIENTO",
                principalSchema: "LOGISTICA",
                principalTable: "ALMACEN_MOVIMIENTO",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            // coherencia: cada linea apunta al movimiento que ya la referencia (ver IMovimientoDeAlmacen); su fecha pasa a ser la del movimiento
            migrationBuilder.Sql(@"UPDATE L SET L.ID_MOVIMIENTO = M.ID FROM LOGISTICA.VENTA_LINEA L JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_VENTA = L.ID");
            migrationBuilder.Sql(@"UPDATE L SET L.ID_MOVIMIENTO = M.ID FROM LOGISTICA.SALIDAOBRA_LINEA L JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_SALIDA_OBRA = L.ID");
            migrationBuilder.Sql(@"UPDATE L SET L.ID_MOVIMIENTO = M.ID FROM LOGISTICA.DEVOLUCIONOBRA_LINEA L JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_DEVOLUCION_OBRA = L.ID");

            migrationBuilder.DropColumn(
                name: "SERVIDA_EL",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA");

            migrationBuilder.DropColumn(
                name: "RECIBIDA_EL",
                schema: "LOGISTICA",
                table: "DEVOLUCIONOBRA_LINEA");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DEVOLUCIONOBRA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONOBRA_LINEA");

            migrationBuilder.DropForeignKey(
                name: "FK_SALIDAOBRA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA");

            migrationBuilder.DropForeignKey(
                name: "FK_VENTA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "VENTA_LINEA");

            migrationBuilder.DropIndex(
                name: "I_VENTA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "VENTA_LINEA");

            migrationBuilder.DropIndex(
                name: "I_SALIDAOBRA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA");

            migrationBuilder.DropIndex(
                name: "I_DEVOLUCIONOBRA_LINEA_ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONOBRA_LINEA");

            migrationBuilder.DropColumn(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "VENTA_LINEA");

            migrationBuilder.DropColumn(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA");

            migrationBuilder.DropColumn(
                name: "ID_MOVIMIENTO",
                schema: "LOGISTICA",
                table: "DEVOLUCIONOBRA_LINEA");

            migrationBuilder.AddColumn<DateTime>(
                name: "SERVIDA_EL",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                type: "DATETIME2(7)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RECIBIDA_EL",
                schema: "LOGISTICA",
                table: "DEVOLUCIONOBRA_LINEA",
                type: "DATETIME2(7)",
                nullable: true);

            migrationBuilder.Sql(@"UPDATE L SET L.SERVIDA_EL = M.REALIZADO_EL FROM LOGISTICA.SALIDAOBRA_LINEA L JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_SALIDA_OBRA = L.ID");
            migrationBuilder.Sql(@"UPDATE L SET L.RECIBIDA_EL = M.REALIZADO_EL FROM LOGISTICA.DEVOLUCIONOBRA_LINEA L JOIN LOGISTICA.ALMACEN_MOVIMIENTO M ON M.ID_LINEA_DEVOLUCION_OBRA = L.ID");
        }
    }
}
