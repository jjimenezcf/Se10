using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migraciones.Migrations
{
    /// <inheritdoc />
    public partial class SalidasDeObra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ID_LINEA_SALIDA_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO",
                type: "INT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ID_SOBRANTE_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO",
                type: "INT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_AUDITORIA",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_ELEMENTO = table.Column<int>(type: "INT", nullable: false),
                    ID_USUARIO = table.Column<int>(type: "INT", nullable: false),
                    OPERACION = table.Column<string>(type: "CHAR(1)", nullable: false),
                    REGISTRO = table.Column<string>(type: "VARCHAR(MAX)", nullable: false),
                    AUDITADO_EL = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_AUDITORIA", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_ESTADO",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NOMBRE = table.Column<string>(type: "VARCHAR(250)", nullable: false),
                    ID_PERMISO = table.Column<int>(type: "INT", nullable: false),
                    INICIAL = table.Column<bool>(type: "BIT", nullable: false),
                    TERMINADO = table.Column<bool>(type: "BIT", nullable: false),
                    CANCELADO = table.Column<bool>(type: "BIT", nullable: false),
                    ORDEN = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_ESTADO", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ESTADO_ID_PERMISO",
                        column: x => x.ID_PERMISO,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_TIPO",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_INTERVENTOR = table.Column<int>(type: "INT", nullable: false),
                    NOMBRE = table.Column<string>(type: "VARCHAR(250)", nullable: false),
                    ID_PADRE = table.Column<int>(type: "INT", nullable: true),
                    ID_GESTOR = table.Column<int>(type: "INT", nullable: false),
                    ID_CONSULTOR = table.Column<int>(type: "INT", nullable: false),
                    ID_ADM = table.Column<int>(type: "INT", nullable: false),
                    ACTIVO = table.Column<bool>(type: "BIT", nullable: false),
                    TIPO_DTM = table.Column<string>(type: "VARCHAR(250)", nullable: false),
                    TIPO_DTO = table.Column<string>(type: "VARCHAR(250)", nullable: false),
                    CLASE_DE_LIBRO = table.Column<string>(type: "VARCHAR(20)", nullable: false),
                    SIGLA = table.Column<string>(type: "VARCHAR(5)", nullable: false),
                    MASCARA = table.Column<string>(type: "VARCHAR(255)", nullable: true),
                    MARCADOR = table.Column<string>(type: "VARCHAR(255)", nullable: true),
                    NOMBRE_MODIFICABLE = table.Column<bool>(type: "BIT", nullable: false, defaultValue: true),
                    PERMITE_CREAR = table.Column<bool>(type: "BIT", nullable: false, defaultValue: true),
                    EDITAR_TRAS_CREAR = table.Column<bool>(type: "BIT", nullable: false, defaultValue: true),
                    ID_ESTADO = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_TIPO", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TIPO_ID_ADM",
                        column: x => x.ID_ADM,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TIPO_ID_CONSULTOR",
                        column: x => x.ID_CONSULTOR,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TIPO_ID_ESTADO",
                        column: x => x.ID_ESTADO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_ESTADO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TIPO_ID_GESTOR",
                        column: x => x.ID_GESTOR,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TIPO_ID_INTERVENTOR",
                        column: x => x.ID_INTERVENTOR,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TIPO_ID_PADRE",
                        column: x => x.ID_PADRE,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_TIPO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_TRANSICION",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NOMBRE = table.Column<string>(type: "VARCHAR(250)", nullable: false),
                    ID_ORIGEN = table.Column<int>(type: "INT", nullable: false),
                    ID_DESTINO = table.Column<int>(type: "INT", nullable: false),
                    DEL_SISTEMA = table.Column<bool>(type: "BIT", nullable: false),
                    CON_OBSERVACION = table.Column<bool>(type: "BIT", nullable: false),
                    POR_DEFECCTO = table.Column<bool>(type: "BIT", nullable: false, defaultValue: false),
                    ASUNTO = table.Column<string>(type: "VARCHAR(250)", nullable: true),
                    ID_PERMISO = table.Column<int>(type: "INT", nullable: false),
                    ACTIVO = table.Column<bool>(type: "BIT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_TRANSICION", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TRANSICION_ID_DESTINO",
                        column: x => x.ID_DESTINO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_ESTADO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TRANSICION_ID_ORIGEN",
                        column: x => x.ID_ORIGEN,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_ESTADO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TRANSICION_ID_PERMISO",
                        column: x => x.ID_PERMISO,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_ALMACEN = table.Column<int>(type: "INT", nullable: false),
                    ID_EXPEDIENTE = table.Column<int>(type: "INT", nullable: false),
                    SOLICITADO_EL = table.Column<DateTime>(type: "DATETIME2(7)", nullable: true),
                    ENTREGARLA_EL = table.Column<DateTime>(type: "DATETIME2(7)", nullable: true),
                    NOMBRE = table.Column<string>(type: "VARCHAR(250)", nullable: false),
                    FECCRE = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false),
                    ID_CREADOR = table.Column<int>(type: "INT", nullable: false),
                    FECMOD = table.Column<DateTime>(type: "DATETIME2(7)", nullable: true),
                    ID_MODIFICADOR = table.Column<int>(type: "INT", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    ID_CG = table.Column<int>(type: "INT", nullable: false),
                    ID_TIPO = table.Column<int>(type: "INT", nullable: false),
                    DESCRIPCION = table.Column<string>(type: "VARCHAR(2000)", maxLength: 2000, nullable: true),
                    REFERENCIA = table.Column<string>(type: "VARCHAR(20)", maxLength: 20, nullable: false),
                    ID_ESTADO = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ID_ALMACEN",
                        column: x => x.ID_ALMACEN,
                        principalSchema: "LOGISTICA",
                        principalTable: "ALMACEN",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ID_CG",
                        column: x => x.ID_CG,
                        principalSchema: "TERCEROS",
                        principalTable: "CENTRO_GESTOR",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ID_CREADOR",
                        column: x => x.ID_CREADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ID_ESTADO",
                        column: x => x.ID_ESTADO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_ESTADO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ID_EXPEDIENTE",
                        column: x => x.ID_EXPEDIENTE,
                        principalSchema: "EXPEDIENTE",
                        principalTable: "EXPEDIENTE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ID_MODIFICADOR",
                        column: x => x.ID_MODIFICADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ID_TIPO",
                        column: x => x.ID_TIPO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_TIPO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_ACCION",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_TRANSICION = table.Column<int>(type: "INT", nullable: false),
                    ID_ACCION = table.Column<int>(type: "INT", nullable: false),
                    PARAMETROS = table.Column<string>(type: "VARCHAR(2000)", nullable: true),
                    DESCRIPCION = table.Column<string>(type: "VARCHAR(2000)", nullable: true),
                    MOMENTO = table.Column<string>(type: "VARCHAR(1)", nullable: false),
                    ORDEN = table.Column<int>(type: "INT", nullable: false),
                    ACTIVO = table.Column<bool>(type: "BIT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_ACCION", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ACCION_ID_ACCION",
                        column: x => x.ID_ACCION,
                        principalSchema: "ENTORNO",
                        principalTable: "ACCION",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ACCION_ID_TRANSICION",
                        column: x => x.ID_TRANSICION,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_TRANSICION",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_ARCHIVADOR",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_ELEMENTO1 = table.Column<int>(type: "INT", nullable: false),
                    ID_ELEMENTO2 = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_ARCHIVADOR", x => x.ID);
                    table.UniqueConstraint("AK_SALIDAOBRA_ARCHIVADOR", x => new { x.ID_ELEMENTO1, x.ID_ELEMENTO2 });
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ARCHIVADOR_ID_ELEMENTO1",
                        column: x => x.ID_ELEMENTO1,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ARCHIVADOR_ID_ELEMENTO2",
                        column: x => x.ID_ELEMENTO2,
                        principalSchema: "SISDOC",
                        principalTable: "ARCHIVADOR",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_ARCHIVO",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_ELEMENTO1 = table.Column<int>(type: "INT", nullable: false),
                    ID_ELEMENTO2 = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_ARCHIVO", x => x.ID);
                    table.UniqueConstraint("AK_SALIDAOBRA_ARCHIVO", x => new { x.ID_ELEMENTO1, x.ID_ELEMENTO2 });
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ARCHIVO_ID_ELEMENTO1",
                        column: x => x.ID_ELEMENTO1,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_ARCHIVO_ID_ELEMENTO2",
                        column: x => x.ID_ELEMENTO2,
                        principalSchema: "SISDOC",
                        principalTable: "ARCHIVO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_LINEA",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_ELEMENTO = table.Column<int>(type: "INT", nullable: false),
                    ORDEN = table.Column<int>(type: "INT", nullable: false),
                    ID_UNITARIO = table.Column<int>(type: "INT", nullable: false),
                    CANTIDAD = table.Column<decimal>(type: "DECIMAL(18,6)", nullable: false),
                    PRECIO = table.Column<decimal>(type: "DECIMAL(18,6)", nullable: false),
                    ENTREGAR_EL = table.Column<DateTime>(type: "DATETIME2(7)", nullable: true),
                    SERVIDA_EL = table.Column<DateTime>(type: "DATETIME2(7)", nullable: true),
                    ID_CREADOR = table.Column<int>(type: "INT", nullable: false),
                    FECCRE = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false),
                    ID_MODIFICADOR = table.Column<int>(type: "INT", nullable: true),
                    FECMOD = table.Column<DateTime>(type: "DATETIME2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_LINEA", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_LINEA_ID_CREADOR",
                        column: x => x.ID_CREADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_LINEA_ID_ELEMENTO",
                        column: x => x.ID_ELEMENTO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_LINEA_ID_MODIFICADOR",
                        column: x => x.ID_MODIFICADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_LINEA_ID_UNITARIO",
                        column: x => x.ID_UNITARIO,
                        principalSchema: "MT",
                        principalTable: "UNITARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql(@"
CREATE FUNCTION [LOGISTICA].[CC_SALIDAOBRA_NOMBRE] (@id_elemento int)
RETURNS VarChar(250)
AS
begin
  declare @resultado VARCHAR(250)

  select @resultado = NOMBRE from LOGISTICA.SALIDAOBRA where id = @id_elemento
  return @resultado
END
");

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_OBSERVACION",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NOMBRE = table.Column<string>(type: "VARCHAR(250)", nullable: false),
                    ID_ELEMENTO = table.Column<int>(type: "INT", nullable: false),
                    DESCRIPCION = table.Column<string>(type: "VARCHAR(2000)", maxLength: 2000, nullable: true),
                    ID_CREADOR = table.Column<int>(type: "INT", nullable: false),
                    CREADO_EL = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false),
                    CREADOR = table.Column<string>(type: "VARCHAR(255)", nullable: true, computedColumnSql: "ENTORNO.CC_USUARIO_EXPRESION(ID_CREADOR)"),
                    ELEMENTO = table.Column<string>(type: "VARCHAR(255)", nullable: true, computedColumnSql: "LOGISTICA.CC_SALIDAOBRA_NOMBRE(ID_ELEMENTO)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_OBSERVACION", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_OBSERVACION_ID_CREADOR",
                        column: x => x.ID_CREADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_OBSERVACION_ID_ELEMENTO",
                        column: x => x.ID_ELEMENTO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_PERMISO",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_ELEMENTO = table.Column<int>(type: "INT", nullable: false),
                    ID_GESTOR = table.Column<int>(type: "INT", nullable: false),
                    ID_CONSULTOR = table.Column<int>(type: "INT", nullable: false),
                    ID_ADM = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_PERMISO", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_PERMISO_ID_ADM",
                        column: x => x.ID_ADM,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_PERMISO_ID_CONSULTOR",
                        column: x => x.ID_CONSULTOR,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_PERMISO_ID_ELEMENTO",
                        column: x => x.ID_ELEMENTO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_PERMISO_ID_GESTOR",
                        column: x => x.ID_GESTOR,
                        principalSchema: "SEGURIDAD",
                        principalTable: "PERMISO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_TRAZA",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NOMBRE = table.Column<string>(type: "VARCHAR(250)", nullable: false),
                    ID_ELEMENTO = table.Column<int>(type: "INT", nullable: false),
                    DESCRIPCION = table.Column<string>(type: "VARCHAR(2000)", maxLength: 2000, nullable: true),
                    ID_CREADOR = table.Column<int>(type: "INT", nullable: false),
                    CREADO_EL = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false),
                    CREADOR = table.Column<string>(type: "VARCHAR(255)", nullable: true, computedColumnSql: "ENTORNO.CC_USUARIO_EXPRESION(ID_CREADOR)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_TRAZA", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TRAZA_ID_CREADOR",
                        column: x => x.ID_CREADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_TRAZA_ID_ELEMENTO",
                        column: x => x.ID_ELEMENTO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_SOBRANTE",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_ELEMENTO = table.Column<int>(type: "INT", nullable: false),
                    ID_LINEA = table.Column<int>(type: "INT", nullable: false),
                    DEVUELTO_EL = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false),
                    CANTIDAD = table.Column<decimal>(type: "DECIMAL(18,6)", nullable: false),
                    PRECIO = table.Column<decimal>(type: "DECIMAL(18,6)", nullable: false),
                    ID_CREADOR = table.Column<int>(type: "INT", nullable: false),
                    FECCRE = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false),
                    ID_MODIFICADOR = table.Column<int>(type: "INT", nullable: true),
                    FECMOD = table.Column<DateTime>(type: "DATETIME2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_SOBRANTE", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_SOBRANTE_ID_CREADOR",
                        column: x => x.ID_CREADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_SOBRANTE_ID_ELEMENTO",
                        column: x => x.ID_ELEMENTO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_SOBRANTE_ID_LINEA",
                        column: x => x.ID_LINEA,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_LINEA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_SOBRANTE_ID_MODIFICADOR",
                        column: x => x.ID_MODIFICADOR,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SALIDAOBRA_HISTORIA",
                schema: "LOGISTICA",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ID_ELEMENTO = table.Column<int>(type: "INT", nullable: false),
                    FECHA = table.Column<DateTime>(type: "DATETIME2(7)", nullable: false),
                    ID_USUARIO = table.Column<int>(type: "INT", nullable: false),
                    ID_ESTADO = table.Column<int>(type: "INT", nullable: false),
                    TIEMPO = table.Column<long>(type: "BIGINT", nullable: true),
                    ID_TRANSICION = table.Column<int>(type: "INT", nullable: true),
                    ID_OBSERVACION = table.Column<int>(type: "INT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SALIDAOBRA_HISTORIA", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_HISTORIA_ID_ELEMENTO",
                        column: x => x.ID_ELEMENTO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_HISTORIA_ID_ESTADO",
                        column: x => x.ID_ESTADO,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_ESTADO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_HISTORIA_ID_OBSERVACION",
                        column: x => x.ID_OBSERVACION,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_OBSERVACION",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_HISTORIA_ID_TRANSICION",
                        column: x => x.ID_TRANSICION,
                        principalSchema: "LOGISTICA",
                        principalTable: "SALIDAOBRA_TRANSICION",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SALIDAOBRA_HISTORIA_ID_USUARIO",
                        column: x => x.ID_USUARIO,
                        principalSchema: "ENTORNO",
                        principalTable: "USUARIO",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "I_ALMACEN_MOVIMIENTO_ID_LINEA_SALIDA_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO",
                column: "ID_LINEA_SALIDA_OBRA");

            migrationBuilder.CreateIndex(
                name: "I_ALMACEN_MOVIMIENTO_ID_SOBRANTE_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO",
                column: "ID_SOBRANTE_OBRA");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ID_ALMACEN",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "ID_ALMACEN");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ID_CG",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "ID_CG");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ID_CREADOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "ID_CREADOR");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ID_ESTADO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "ID_ESTADO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ID_EXPEDIENTE",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "ID_EXPEDIENTE");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ID_MODIFICADOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "ID_MODIFICADOR");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ID_TIPO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "ID_TIPO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_NOMBRE",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "NOMBRE");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_REFERENCIA",
                schema: "LOGISTICA",
                table: "SALIDAOBRA",
                column: "REFERENCIA",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_ACCION_POR_ORDEN",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ACCION",
                columns: new[] { "ID_TRANSICION", "MOMENTO", "ORDEN" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ACCION_ID_ACCION",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ACCION",
                column: "ID_ACCION");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ACCION_ID_TRANSICION",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ACCION",
                column: "ID_TRANSICION");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ARCHIVADOR_ID_ELEMENTO1",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ARCHIVADOR",
                column: "ID_ELEMENTO1");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ARCHIVADOR_ID_ELEMENTO2",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ARCHIVADOR",
                column: "ID_ELEMENTO2");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ARCHIVO_ID_ELEMENTO1",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ARCHIVO",
                column: "ID_ELEMENTO1");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ARCHIVO_ID_ELEMENTO2",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ARCHIVO",
                column: "ID_ELEMENTO2");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_AUDITORIA_ID_ELEMENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_AUDITORIA",
                column: "ID_ELEMENTO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_AUDITORIA_ID_USUARIO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_AUDITORIA",
                column: "ID_USUARIO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ESTADO_ID_PERMISO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ESTADO",
                column: "ID_PERMISO",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_ESTADO_NOMBRE",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_ESTADO",
                column: "NOMBRE",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_HISTORIA_ID_ELEMENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_HISTORIA",
                column: "ID_ELEMENTO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_HISTORIA_ID_ESTADO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_HISTORIA",
                column: "ID_ESTADO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_HISTORIA_ID_OBSERVACION",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_HISTORIA",
                column: "ID_OBSERVACION");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_HISTORIA_ID_TRANSICION",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_HISTORIA",
                column: "ID_TRANSICION");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_HISTORIA_ID_USUARIO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_HISTORIA",
                column: "ID_USUARIO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_LINEA_ID_CREADOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                column: "ID_CREADOR");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_LINEA_ID_ELEMENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                column: "ID_ELEMENTO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_LINEA_ID_MODIFICADOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                column: "ID_MODIFICADOR");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_LINEA_ID_UNITARIO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_LINEA",
                column: "ID_UNITARIO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_OBSERVACION_ID_CREADOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_OBSERVACION",
                column: "ID_CREADOR");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_OBSERVACION_ID_ELEMENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_OBSERVACION",
                column: "ID_ELEMENTO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_PERMISO_ID_ADM",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_PERMISO",
                column: "ID_ADM",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_PERMISO_ID_CONSULTOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_PERMISO",
                column: "ID_CONSULTOR",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_PERMISO_ID_ELEMENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_PERMISO",
                column: "ID_ELEMENTO",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_PERMISO_ID_GESTOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_PERMISO",
                column: "ID_GESTOR",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_SOBRANTE_ID_CREADOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE",
                column: "ID_CREADOR");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_SOBRANTE_ID_ELEMENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE",
                column: "ID_ELEMENTO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_SOBRANTE_ID_LINEA",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE",
                column: "ID_LINEA");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_SOBRANTE_ID_MODIFICADOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_SOBRANTE",
                column: "ID_MODIFICADOR");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TIPO_ID_ADM",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TIPO",
                column: "ID_ADM",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TIPO_ID_CONSULTOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TIPO",
                column: "ID_CONSULTOR",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TIPO_ID_ESTADO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TIPO",
                column: "ID_ESTADO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TIPO_ID_GESTOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TIPO",
                column: "ID_GESTOR",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TIPO_ID_INTERVENTOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TIPO",
                column: "ID_INTERVENTOR",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TIPO_ID_PADRE",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TIPO",
                column: "ID_PADRE");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TIPO_NOMBRE",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TIPO",
                column: "NOMBRE",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TRANSICION_ID_DESTINO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TRANSICION",
                column: "ID_DESTINO");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TRANSICION_ID_ORIGEN",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TRANSICION",
                column: "ID_ORIGEN");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TRANSICION_ID_PERMISO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TRANSICION",
                column: "ID_PERMISO",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TRANSICION_NOMBRE",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TRANSICION",
                column: "NOMBRE");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TRANSICION_NOMBRE_ID_ORIGEN_ID_DESTINO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TRANSICION",
                columns: new[] { "NOMBRE", "ID_ORIGEN", "ID_DESTINO" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TRAZA_ID_CREADOR",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TRAZA",
                column: "ID_CREADOR");

            migrationBuilder.CreateIndex(
                name: "I_SALIDAOBRA_TRAZA_ID_ELEMENTO",
                schema: "LOGISTICA",
                table: "SALIDAOBRA_TRAZA",
                column: "ID_ELEMENTO");

            migrationBuilder.AddForeignKey(
                name: "FK_ALMACEN_MOVIMIENTO_ID_LINEA_SALIDA_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO",
                column: "ID_LINEA_SALIDA_OBRA",
                principalSchema: "LOGISTICA",
                principalTable: "SALIDAOBRA_LINEA",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ALMACEN_MOVIMIENTO_ID_SOBRANTE_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO",
                column: "ID_SOBRANTE_OBRA",
                principalSchema: "LOGISTICA",
                principalTable: "SALIDAOBRA_SOBRANTE",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ALMACEN_MOVIMIENTO_ID_LINEA_SALIDA_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO");

            migrationBuilder.DropForeignKey(
                name: "FK_ALMACEN_MOVIMIENTO_ID_SOBRANTE_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_ACCION",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_ARCHIVADOR",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_ARCHIVO",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_AUDITORIA",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_HISTORIA",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_PERMISO",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_SOBRANTE",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_TRAZA",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_OBSERVACION",
                schema: "LOGISTICA");

            migrationBuilder.Sql("DROP FUNCTION [LOGISTICA].[CC_SALIDAOBRA_NOMBRE];");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_TRANSICION",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_LINEA",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_TIPO",
                schema: "LOGISTICA");

            migrationBuilder.DropTable(
                name: "SALIDAOBRA_ESTADO",
                schema: "LOGISTICA");

            migrationBuilder.DropIndex(
                name: "I_ALMACEN_MOVIMIENTO_ID_LINEA_SALIDA_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO");

            migrationBuilder.DropIndex(
                name: "I_ALMACEN_MOVIMIENTO_ID_SOBRANTE_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO");

            migrationBuilder.DropColumn(
                name: "ID_LINEA_SALIDA_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO");

            migrationBuilder.DropColumn(
                name: "ID_SOBRANTE_OBRA",
                schema: "LOGISTICA",
                table: "ALMACEN_MOVIMIENTO");
        }
    }
}
