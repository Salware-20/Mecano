using Mecano.Entidad.Utilidades;

namespace Mecano.Tests.Unit;

public class CatalogoInspeccionTests
{
    [Theory]
    [InlineData(20.0, 12.0, "Frontal")]
    [InlineData(49.99, 25.99, "Frontal")]
    [InlineData(50.0, 12.0, "Trasera")]
    [InlineData(80.0, 25.99, "Trasera")]
    [InlineData(50.0, 26.0, "Superior")]
    [InlineData(35.0, 52.99, "Superior")]
    [InlineData(50.0, 53.0, "Lateral Izquierda")]
    [InlineData(50.0, 76.49, "Lateral Izquierda")]
    [InlineData(50.0, 76.5, "Lateral Derecha")]
    [InlineData(90.0, 95.0, "Lateral Derecha")]
    public void DetectarVistaPorCoordenadas_clasifica_los_cinco_cuadrantes(
        double x, double y, string esperado)
    {
        var vista = CatalogoInspeccion.DetectarVistaPorCoordenadas((decimal)x, (decimal)y);
        Assert.Equal(esperado, vista);
    }

    [Theory]
    [InlineData(0, "E")]
    [InlineData(2, "E")]
    [InlineData(25, "1/4")]
    [InlineData(50, "1/2")]
    [InlineData(75, "3/4")]
    [InlineData(100, "F")]
    [InlineData(60, "60%")]
    [InlineData(15, "15%")]
    public void FormatearEtiquetaCombustible_aplica_tolerancia_y_porcentajes(int porcentaje, string esperado)
    {
        Assert.Equal(esperado, CatalogoInspeccion.FormatearEtiquetaCombustible(porcentaje));
    }

    [Fact]
    public void Catalogo_tiene_nueve_carrocerias_y_cinco_categorias()
    {
        Assert.Equal(9, CatalogoInspeccion.ModelosVehiculo.Count);
        Assert.Equal(5, CatalogoInspeccion.CategoriasAveria.Count);
        Assert.True(CatalogoInspeccion.ItemsInteriorBase.Count >= 7);
    }

    [Theory]
    [InlineData("Toyota Hilux", "pickup")]
    [InlineData("Hyundai Tucson", "suv")]
    [InlineData("Honda CR-V", "suv")]
    [InlineData("Nissan Kicks", "crossover")]
    [InlineData("Volkswagen Golf", "hatchback")]
    [InlineData("Toyota Corolla", "sedan")]
    public void InferirCarroceriaDesdeTexto_identifica_carrocerias_comunes(string texto, string esperado)
    {
        Assert.Equal(esperado, CatalogoInspeccion.InferirCarroceriaDesdeTexto(texto));
    }
}
