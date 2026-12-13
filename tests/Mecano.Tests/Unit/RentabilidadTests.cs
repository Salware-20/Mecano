using System.Collections.Generic;
using Mecano.Entidad.DTOs;
using Mecano.Entidad.DTOs.Dashboard;
using Mecano.Entidad.DTOs.Repuestos;
using Xunit;

namespace Mecano.Tests.Unit;

public class RentabilidadTests
{
    [Fact]
    public void CitaDetalle_suma_al_facturado_solo_los_repuestos_cobrados()
    {
        var cita = new CitaDetalleDTO
        {
            PrecioAcordado = 30000m,
            Repuestos = new List<CitaRepuestoDTO>
            {
                new()
                {
                    Nombre = "Pastillas",
                    Cantidad = 2,
                    PrecioUnitario = 5000m,
                    CostoUnitario = 2000m,
                    CobrarAlCliente = true
                },
                new()
                {
                    Nombre = "Filtro incluido",
                    Cantidad = 1,
                    PrecioUnitario = 10000m,
                    CostoUnitario = 4000m,
                    CobrarAlCliente = false
                }
            }
        };

        Assert.Equal(10000m, cita.RepuestosCobrados);
        Assert.Equal(8000m, cita.CostoRepuestos);
        Assert.Equal(40000m, cita.TotalFacturado);
        Assert.Equal(32000m, cita.UtilidadBruta);
    }

    [Fact]
    public void ResumenRepuesto_calcula_utilidad_como_cobrado_menos_costo()
    {
        var resumen = new ResumenRepuestoDTO
        {
            Nombre = "Aceite",
            Cantidad = 3,
            Cobrado = 105000m,
            Costo = 66000m
        };

        Assert.Equal(39000m, resumen.Utilidad);
    }

    [Fact]
    public void CitaRepuesto_calcula_subtotal_y_costo_por_cantidad()
    {
        var linea = new Mecano.Entidad.Clases.CitaRepuesto
        {
            Cantidad = 4,
            PrecioUnitario = 7500m,
            CostoUnitario = 3500m
        };

        Assert.Equal(30000m, linea.Subtotal);
        Assert.Equal(14000m, linea.CostoTotal);
    }
}
