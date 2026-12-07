using System;
using System.Collections.Generic;
using System.Linq;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs.Reportes;
using Mecano.Entidad.Utilidades;
using Xunit;

namespace Mecano.Tests.Unit;

public class ReporteCsvTests
{
    [Fact]
    public void Generar_incluye_encabezado_y_una_fila_por_cita()
    {
        var csv = ReporteCsv.Generar(new[]
        {
            new CitaReporteDTO
            {
                CitaId = 7,
                Fecha = new DateTime(2026, 12, 4),
                HoraInicio = new TimeOnly(9, 30),
                HoraFin = new TimeOnly(10, 30),
                ClienteNombre = "Ana Pérez",
                VehiculoDescripcion = "Toyota Corolla",
                VehiculoPlaca = "ABC123",
                ServicioNombre = "Cambio de pastillas",
                MecanicosNombres = "Carlos, María",
                Estado = EstadoCita.Finalizado,
                PrecioAcordado = 25000m,
                RepuestosDetalle = "Pastillas x1 (cobrado)",
                RepuestosCobrados = 25000m,
                CostoRepuestos = 10000m,
                TotalFacturado = 50000m,
                UtilidadBruta = 40000m
            }
        });

        var lineas = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(2, lineas.Length);
        Assert.StartsWith("\uFEFFCitaId;Fecha;HoraInicio", lineas[0]);
        Assert.Equal(
            "7;04/12/2026;09:30;10:30;Ana Pérez;Toyota Corolla;ABC123;" +
            "Cambio de pastillas;Carlos, María;Finalizado;25000,00;Pastillas x1 (cobrado);" +
            "25000,00;10000,00;50000,00;40000,00",
            lineas[1]);
    }

    [Fact]
    public void Generar_escapa_punto_y_coma_comillas_y_saltos_de_linea()
    {
        var csv = ReporteCsv.Generar(new[]
        {
            new CitaReporteDTO
            {
                ClienteNombre = "Pérez; \"Ana\"",
                VehiculoDescripcion = "Línea 1\nLínea 2",
                ServicioNombre = "Normal",
                Estado = EstadoCita.Pendiente,
                PrecioAcordado = 1000m
            }
        });

        Assert.Contains("\"Pérez; \"\"Ana\"\"\"", csv);
        Assert.Contains("\"Línea 1\nLínea 2\"", csv);
    }

    [Theory]
    [InlineData("=SUM(A1:A2)")]
    [InlineData("+123")]
    [InlineData("-123")]
    [InlineData("@comando")]
    public void Generar_neutraliza_formulas_al_inicio_de_una_celda(string valor)
    {
        var csv = ReporteCsv.Generar(new[]
        {
            new CitaReporteDTO
            {
                ClienteNombre = valor,
                ServicioNombre = "Servicio",
                Estado = EstadoCita.Pendiente,
                PrecioAcordado = 1000m
            }
        });

        Assert.Contains($"'{valor}", csv);
    }

    [Fact]
    public void Generar_sin_citas_solo_devuelve_el_encabezado()
    {
        var csv = ReporteCsv.Generar(Enumerable.Empty<CitaReporteDTO>());
        var lineas = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        Assert.Single(lineas);
        Assert.StartsWith("\uFEFFCitaId;", lineas[0]);
    }
}
