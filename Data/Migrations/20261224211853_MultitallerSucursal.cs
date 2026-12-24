using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Mecano.Data.Migrations
{
    /// <inheritdoc />
    public partial class MultitallerSucursal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Vehiculo_Placa",
                table: "Vehiculo");

            migrationBuilder.DropIndex(
                name: "IX_Repuesto_Codigo",
                table: "Repuesto");

            migrationBuilder.DropIndex(
                name: "IX_Cliente_CedulaIdentidad_TipoIdentificacion",
                table: "Cliente");

            migrationBuilder.DropIndex(
                name: "IX_Cita_Fecha_Estado",
                table: "Cita");

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Vehiculo",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Servicio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Repuesto",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "NotificacionLog",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Mecanico",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "InspeccionMarcas",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "InspeccionInteriorItems",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "InspeccionesVehiculares",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Comentario",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Cliente",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "CitaRepuesto",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "CitaMecanico",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SucursalId",
                table: "Cita",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Cita",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Categorias",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "AuditoriaLogs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EsDueno",
                table: "Administradors",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TallerId",
                table: "Administradors",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Talleres",
                columns: table => new
                {
                    TallerId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ZonaHoraria = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Talleres", x => x.TallerId);
                });

            migrationBuilder.CreateTable(
                name: "Sucursales",
                columns: table => new
                {
                    SucursalId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TallerId = table.Column<int>(type: "integer", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Direccion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Telefono = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    EsPrincipal = table.Column<bool>(type: "boolean", nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sucursales", x => x.SucursalId);
                    table.ForeignKey(
                        name: "FK_Sucursales_Talleres_TallerId",
                        column: x => x.TallerId,
                        principalTable: "Talleres",
                        principalColumn: "TallerId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Backfill para instalaciones con datos previos a la división por talleres:
            // crea un taller y su sucursal principal solo si ya existe algún registro y
            // asigna todos los datos existentes a ese taller. Si la base está vacía no
            // crea nada y las columnas quedan listas para ser NOT NULL.
            migrationBuilder.Sql(@"
DO $$
DECLARE
    v_taller_id integer;
    v_sucursal_id integer;
    v_hay_datos boolean;
BEGIN
    SELECT (
        EXISTS (SELECT 1 FROM ""Administradors"")
        OR EXISTS (SELECT 1 FROM ""Categorias"")
        OR EXISTS (SELECT 1 FROM ""Servicio"")
        OR EXISTS (SELECT 1 FROM ""Repuesto"")
        OR EXISTS (SELECT 1 FROM ""Mecanico"")
        OR EXISTS (SELECT 1 FROM ""Cliente"")
        OR EXISTS (SELECT 1 FROM ""Vehiculo"")
        OR EXISTS (SELECT 1 FROM ""Cita"")
        OR EXISTS (SELECT 1 FROM ""CitaMecanico"")
        OR EXISTS (SELECT 1 FROM ""CitaRepuesto"")
        OR EXISTS (SELECT 1 FROM ""Comentario"")
        OR EXISTS (SELECT 1 FROM ""InspeccionesVehiculares"")
        OR EXISTS (SELECT 1 FROM ""InspeccionMarcas"")
        OR EXISTS (SELECT 1 FROM ""InspeccionInteriorItems"")
        OR EXISTS (SELECT 1 FROM ""NotificacionLog"")
        OR EXISTS (SELECT 1 FROM ""AuditoriaLogs"")
    ) INTO v_hay_datos;

    IF v_hay_datos THEN
        INSERT INTO ""Talleres"" (""Nombre"", ""ZonaHoraria"", ""Activo"", ""FechaCreacion"")
        VALUES ('Taller Principal', 'America/Costa_Rica', true, now() AT TIME ZONE 'UTC')
        RETURNING ""TallerId"" INTO v_taller_id;

        INSERT INTO ""Sucursales"" (""TallerId"", ""Nombre"", ""EsPrincipal"", ""Activa"", ""FechaCreacion"")
        VALUES (v_taller_id, 'Sucursal Principal', true, true, now() AT TIME ZONE 'UTC')
        RETURNING ""SucursalId"" INTO v_sucursal_id;

        UPDATE ""Administradors"" SET ""TallerId"" = v_taller_id WHERE ""EsAdminGlobal"" = false;
        UPDATE ""Categorias"" SET ""TallerId"" = v_taller_id;
        UPDATE ""Servicio"" SET ""TallerId"" = v_taller_id;
        UPDATE ""Repuesto"" SET ""TallerId"" = v_taller_id;
        UPDATE ""Mecanico"" SET ""TallerId"" = v_taller_id;
        UPDATE ""Cliente"" SET ""TallerId"" = v_taller_id;
        UPDATE ""Vehiculo"" SET ""TallerId"" = v_taller_id;
        UPDATE ""Cita"" SET ""TallerId"" = v_taller_id, ""SucursalId"" = v_sucursal_id;
        UPDATE ""CitaMecanico"" SET ""TallerId"" = v_taller_id;
        UPDATE ""CitaRepuesto"" SET ""TallerId"" = v_taller_id;
        UPDATE ""Comentario"" SET ""TallerId"" = v_taller_id;
        UPDATE ""InspeccionesVehiculares"" SET ""TallerId"" = v_taller_id;
        UPDATE ""InspeccionMarcas"" SET ""TallerId"" = v_taller_id;
        UPDATE ""InspeccionInteriorItems"" SET ""TallerId"" = v_taller_id;
        UPDATE ""NotificacionLog"" SET ""TallerId"" = v_taller_id;
        UPDATE ""AuditoriaLogs"" SET ""TallerId"" = v_taller_id;
    END IF;
END $$;");

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "Vehiculo",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "Servicio",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "Repuesto",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "NotificacionLog",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "Mecanico",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "InspeccionMarcas",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "InspeccionInteriorItems",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "InspeccionesVehiculares",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "Comentario",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "Cliente",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "CitaRepuesto",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "CitaMecanico",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "SucursalId",
                table: "Cita",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "Cita",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TallerId",
                table: "Categorias",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculo_TallerId_Placa",
                table: "Vehiculo",
                columns: new[] { "TallerId", "Placa" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Servicio_TallerId",
                table: "Servicio",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_Repuesto_TallerId_Codigo",
                table: "Repuesto",
                columns: new[] { "TallerId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificacionLog_TallerId",
                table: "NotificacionLog",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_Mecanico_TallerId",
                table: "Mecanico",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionMarcas_TallerId",
                table: "InspeccionMarcas",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionInteriorItems_TallerId",
                table: "InspeccionInteriorItems",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionesVehiculares_TallerId",
                table: "InspeccionesVehiculares",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_Comentario_TallerId",
                table: "Comentario",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_TallerId_CedulaIdentidad_TipoIdentificacion",
                table: "Cliente",
                columns: new[] { "TallerId", "CedulaIdentidad", "TipoIdentificacion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CitaRepuesto_TallerId",
                table: "CitaRepuesto",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_CitaMecanico_TallerId",
                table: "CitaMecanico",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_Cita_SucursalId",
                table: "Cita",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "IX_Cita_TallerId_Fecha_Estado",
                table: "Cita",
                columns: new[] { "TallerId", "Fecha", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Cita_TallerId_SucursalId",
                table: "Cita",
                columns: new[] { "TallerId", "SucursalId" });

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_TallerId",
                table: "Categorias",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditoriaLogs_TallerId",
                table: "AuditoriaLogs",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_Administradors_TallerId",
                table: "Administradors",
                column: "TallerId");

            migrationBuilder.CreateIndex(
                name: "IX_Sucursales_TallerId_Activa",
                table: "Sucursales",
                columns: new[] { "TallerId", "Activa" });

            migrationBuilder.AddForeignKey(
                name: "FK_Administradors_Talleres_TallerId",
                table: "Administradors",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AuditoriaLogs_Talleres_TallerId",
                table: "AuditoriaLogs",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Categorias_Talleres_TallerId",
                table: "Categorias",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Cita_Sucursales_SucursalId",
                table: "Cita",
                column: "SucursalId",
                principalTable: "Sucursales",
                principalColumn: "SucursalId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Cita_Talleres_TallerId",
                table: "Cita",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CitaMecanico_Talleres_TallerId",
                table: "CitaMecanico",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CitaRepuesto_Talleres_TallerId",
                table: "CitaRepuesto",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Cliente_Talleres_TallerId",
                table: "Cliente",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Comentario_Talleres_TallerId",
                table: "Comentario",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InspeccionesVehiculares_Talleres_TallerId",
                table: "InspeccionesVehiculares",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InspeccionInteriorItems_Talleres_TallerId",
                table: "InspeccionInteriorItems",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InspeccionMarcas_Talleres_TallerId",
                table: "InspeccionMarcas",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Mecanico_Talleres_TallerId",
                table: "Mecanico",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_NotificacionLog_Talleres_TallerId",
                table: "NotificacionLog",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Repuesto_Talleres_TallerId",
                table: "Repuesto",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Servicio_Talleres_TallerId",
                table: "Servicio",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehiculo_Talleres_TallerId",
                table: "Vehiculo",
                column: "TallerId",
                principalTable: "Talleres",
                principalColumn: "TallerId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Administradors_Talleres_TallerId",
                table: "Administradors");

            migrationBuilder.DropForeignKey(
                name: "FK_AuditoriaLogs_Talleres_TallerId",
                table: "AuditoriaLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_Categorias_Talleres_TallerId",
                table: "Categorias");

            migrationBuilder.DropForeignKey(
                name: "FK_Cita_Sucursales_SucursalId",
                table: "Cita");

            migrationBuilder.DropForeignKey(
                name: "FK_Cita_Talleres_TallerId",
                table: "Cita");

            migrationBuilder.DropForeignKey(
                name: "FK_CitaMecanico_Talleres_TallerId",
                table: "CitaMecanico");

            migrationBuilder.DropForeignKey(
                name: "FK_CitaRepuesto_Talleres_TallerId",
                table: "CitaRepuesto");

            migrationBuilder.DropForeignKey(
                name: "FK_Cliente_Talleres_TallerId",
                table: "Cliente");

            migrationBuilder.DropForeignKey(
                name: "FK_Comentario_Talleres_TallerId",
                table: "Comentario");

            migrationBuilder.DropForeignKey(
                name: "FK_InspeccionesVehiculares_Talleres_TallerId",
                table: "InspeccionesVehiculares");

            migrationBuilder.DropForeignKey(
                name: "FK_InspeccionInteriorItems_Talleres_TallerId",
                table: "InspeccionInteriorItems");

            migrationBuilder.DropForeignKey(
                name: "FK_InspeccionMarcas_Talleres_TallerId",
                table: "InspeccionMarcas");

            migrationBuilder.DropForeignKey(
                name: "FK_Mecanico_Talleres_TallerId",
                table: "Mecanico");

            migrationBuilder.DropForeignKey(
                name: "FK_NotificacionLog_Talleres_TallerId",
                table: "NotificacionLog");

            migrationBuilder.DropForeignKey(
                name: "FK_Repuesto_Talleres_TallerId",
                table: "Repuesto");

            migrationBuilder.DropForeignKey(
                name: "FK_Servicio_Talleres_TallerId",
                table: "Servicio");

            migrationBuilder.DropForeignKey(
                name: "FK_Vehiculo_Talleres_TallerId",
                table: "Vehiculo");

            migrationBuilder.DropTable(
                name: "Sucursales");

            migrationBuilder.DropTable(
                name: "Talleres");

            migrationBuilder.DropIndex(
                name: "IX_Vehiculo_TallerId_Placa",
                table: "Vehiculo");

            migrationBuilder.DropIndex(
                name: "IX_Servicio_TallerId",
                table: "Servicio");

            migrationBuilder.DropIndex(
                name: "IX_Repuesto_TallerId_Codigo",
                table: "Repuesto");

            migrationBuilder.DropIndex(
                name: "IX_NotificacionLog_TallerId",
                table: "NotificacionLog");

            migrationBuilder.DropIndex(
                name: "IX_Mecanico_TallerId",
                table: "Mecanico");

            migrationBuilder.DropIndex(
                name: "IX_InspeccionMarcas_TallerId",
                table: "InspeccionMarcas");

            migrationBuilder.DropIndex(
                name: "IX_InspeccionInteriorItems_TallerId",
                table: "InspeccionInteriorItems");

            migrationBuilder.DropIndex(
                name: "IX_InspeccionesVehiculares_TallerId",
                table: "InspeccionesVehiculares");

            migrationBuilder.DropIndex(
                name: "IX_Comentario_TallerId",
                table: "Comentario");

            migrationBuilder.DropIndex(
                name: "IX_Cliente_TallerId_CedulaIdentidad_TipoIdentificacion",
                table: "Cliente");

            migrationBuilder.DropIndex(
                name: "IX_CitaRepuesto_TallerId",
                table: "CitaRepuesto");

            migrationBuilder.DropIndex(
                name: "IX_CitaMecanico_TallerId",
                table: "CitaMecanico");

            migrationBuilder.DropIndex(
                name: "IX_Cita_SucursalId",
                table: "Cita");

            migrationBuilder.DropIndex(
                name: "IX_Cita_TallerId_Fecha_Estado",
                table: "Cita");

            migrationBuilder.DropIndex(
                name: "IX_Cita_TallerId_SucursalId",
                table: "Cita");

            migrationBuilder.DropIndex(
                name: "IX_Categorias_TallerId",
                table: "Categorias");

            migrationBuilder.DropIndex(
                name: "IX_AuditoriaLogs_TallerId",
                table: "AuditoriaLogs");

            migrationBuilder.DropIndex(
                name: "IX_Administradors_TallerId",
                table: "Administradors");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Vehiculo");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Servicio");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Repuesto");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "NotificacionLog");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Mecanico");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "InspeccionMarcas");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "InspeccionInteriorItems");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "InspeccionesVehiculares");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Comentario");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Cliente");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "CitaRepuesto");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "CitaMecanico");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "Cita");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Cita");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Categorias");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "AuditoriaLogs");

            migrationBuilder.DropColumn(
                name: "EsDueno",
                table: "Administradors");

            migrationBuilder.DropColumn(
                name: "TallerId",
                table: "Administradors");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculo_Placa",
                table: "Vehiculo",
                column: "Placa",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Repuesto_Codigo",
                table: "Repuesto",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_CedulaIdentidad_TipoIdentificacion",
                table: "Cliente",
                columns: new[] { "CedulaIdentidad", "TipoIdentificacion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cita_Fecha_Estado",
                table: "Cita",
                columns: new[] { "Fecha", "Estado" });
        }
    }
}
