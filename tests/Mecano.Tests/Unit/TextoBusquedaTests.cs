using Mecano.Entidad.Utilidades;

namespace Mecano.Tests.Unit;

public class TextoBusquedaTests
{
    [Theory]
    [InlineData("José Ángel", "jose angel")]
    [InlineData("  NIÑO\tMuñoz  ", "nino munoz")]
    [InlineData("Toyota Corolla 2020", "toyota corolla 2020")]
    [InlineData(null, "")]
    [InlineData("", "")]
    public void Normalizar_quita_acentos_minusculas_y_espacios_extra(string? entrada, string esperado)
    {
        Assert.Equal(esperado, TextoBusqueda.Normalizar(entrada));
    }

    [Theory]
    [InlineData("jose angel", "jose", true)]
    [InlineData("jose angel", "ANGEL JOSE", true)]
    [InlineData("jose angel", "maria", false)]
    [InlineData("toyota corolla 2020", "corolla 2020", true)]
    [InlineData("toyota corolla 2020", "", true)]
    public void ContieneTodos_exige_todas_las_palabras(string texto, string consulta, bool esperado)
    {
        var textoNormalizado = TextoBusqueda.Normalizar(texto);
        var terminos = TextoBusqueda.ObtenerTerminos(consulta);

        Assert.Equal(esperado, TextoBusqueda.ContieneTodos(textoNormalizado, terminos));
    }

    [Fact]
    public void ObtenerTerminos_ignora_espacios_repetidos_y_acentos()
    {
        Assert.Equal(new[] { "jose", "angel" }, TextoBusqueda.ObtenerTerminos("  JOSÉ   ÁNGEL  "));
    }
}
