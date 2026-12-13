using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mecano.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarPrecioAcordadoCita : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PrecioAcordado",
                table: "Cita",
                type: "decimal(10,2)",
                nullable: false,
                defaultValue: 0m);

            // Backfill: las citas existentes toman el precio actual del servicio.
            // Es la mejor aproximación posible porque el sistema no guardaba
            // historial de precios; el reporte debe documentar esta limitación.
            migrationBuilder.Sql(
                "UPDATE `Cita` c INNER JOIN `Servicio` s ON s.`ServicioId` = c.`ServicioId` " +
                "SET c.`PrecioAcordado` = s.`Precio`;");

            migrationBuilder.CreateIndex(
                name: "IX_Cita_Fecha_Estado",
                table: "Cita",
                columns: new[] { "Fecha", "Estado" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cita_Fecha_Estado",
                table: "Cita");

            migrationBuilder.DropColumn(
                name: "PrecioAcordado",
                table: "Cita");
        }
    }
}
