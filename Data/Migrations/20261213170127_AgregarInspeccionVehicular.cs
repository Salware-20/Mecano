using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mecano.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarInspeccionVehicular : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InspeccionesVehiculares",
                columns: table => new
                {
                    InspeccionVehicularId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    CitaId = table.Column<int>(type: "int", nullable: false),
                    TipoCarroceria = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Kilometraje = table.Column<int>(type: "int", nullable: true),
                    NivelCombustiblePorcentaje = table.Column<int>(type: "int", nullable: false),
                    AsesorNombre = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ObservacionesGenerales = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    FechaCreacion = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspeccionesVehiculares", x => x.InspeccionVehicularId);
                    table.ForeignKey(
                        name: "FK_InspeccionesVehiculares_Cita_CitaId",
                        column: x => x.CitaId,
                        principalTable: "Cita",
                        principalColumn: "CitaId",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "InspeccionInteriorItems",
                columns: table => new
                {
                    InspeccionInteriorItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    InspeccionVehicularId = table.Column<int>(type: "int", nullable: false),
                    Clave = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Etiqueta = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    Observacion = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspeccionInteriorItems", x => x.InspeccionInteriorItemId);
                    table.ForeignKey(
                        name: "FK_InspeccionInteriorItems_InspeccionesVehiculares_InspeccionVe~",
                        column: x => x.InspeccionVehicularId,
                        principalTable: "InspeccionesVehiculares",
                        principalColumn: "InspeccionVehicularId",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "InspeccionMarcas",
                columns: table => new
                {
                    InspeccionMarcaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    InspeccionVehicularId = table.Column<int>(type: "int", nullable: false),
                    CodigoMarca = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Categoria = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Vista = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    PosX = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    PosY = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Tamano = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Observacion = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreadoEn = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspeccionMarcas", x => x.InspeccionMarcaId);
                    table.ForeignKey(
                        name: "FK_InspeccionMarcas_InspeccionesVehiculares_InspeccionVehicular~",
                        column: x => x.InspeccionVehicularId,
                        principalTable: "InspeccionesVehiculares",
                        principalColumn: "InspeccionVehicularId",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionesVehiculares_CitaId",
                table: "InspeccionesVehiculares",
                column: "CitaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionInteriorItems_InspeccionVehicularId_Clave",
                table: "InspeccionInteriorItems",
                columns: new[] { "InspeccionVehicularId", "Clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionMarcas_InspeccionVehicularId",
                table: "InspeccionMarcas",
                column: "InspeccionVehicularId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InspeccionInteriorItems");

            migrationBuilder.DropTable(
                name: "InspeccionMarcas");

            migrationBuilder.DropTable(
                name: "InspeccionesVehiculares");
        }
    }
}
