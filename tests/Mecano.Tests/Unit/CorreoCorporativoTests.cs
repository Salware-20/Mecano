using Mecano.Entidad.Utilidades;

namespace Mecano.Tests.Unit;

public class CorreoCorporativoTests
{
    [Theory]
    [InlineData("  Juan.Perez@mecano.cr ", "juan.perez")]
    [InlineData("JUAN", "juan")]
    [InlineData("juan@GMAIL.com", "juan@gmail.com")]
    public void NormalizarAlias_recorta_minusculas_y_quita_el_dominio_corporativo(
        string entrada, string esperado)
    {
        Assert.Equal(esperado, CorreoCorporativo.NormalizarAlias(entrada));
    }

    [Theory]
    [InlineData("juan", "juan@mecano.cr")]
    [InlineData("Juan.Perez", "juan.perez@mecano.cr")]
    [InlineData("juan@mecano.cr", "juan@mecano.cr")]
    public void Componer_agrega_el_dominio_corporativo_una_sola_vez(string alias, string esperado)
    {
        Assert.Equal(esperado, CorreoCorporativo.Componer(alias));
    }

    [Theory]
    [InlineData("juan", true)]
    [InlineData("juan.perez", true)]
    [InlineData("juan_perez", true)]
    [InlineData("juan-perez", true)]
    [InlineData("juan.perez2", true)]
    [InlineData("Juan", false)]
    [InlineData("juan perez", false)]
    [InlineData("juan..perez", false)]
    [InlineData("juan@mecano.cr", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void EsAliasValido_aplica_el_patron_corporativo(string? alias, bool esperado)
    {
        Assert.Equal(esperado, CorreoCorporativo.EsAliasValido(alias));
    }

    [Fact]
    public void EsAliasValido_acepta_64_caracteres_y_rechaza_65()
    {
        var valido = new string('a', CorreoCorporativo.LargoMaximoAlias);
        var invalido = new string('a', CorreoCorporativo.LargoMaximoAlias + 1);

        Assert.True(CorreoCorporativo.EsAliasValido(valido));
        Assert.False(CorreoCorporativo.EsAliasValido(invalido));
    }

    [Fact]
    public void NormalizarYValidarAlias_devuelve_el_alias_normalizado()
    {
        Assert.Equal("juan.perez", CorreoCorporativo.NormalizarYValidarAlias("  JUAN.PEREZ@mecano.cr "));
    }

    [Theory]
    [InlineData("")]
    [InlineData("juan perez")]
    [InlineData("juan@gmail.com")]
    public void NormalizarYValidarAlias_rechaza_alias_invalidos(string alias)
    {
        Assert.Throws<InvalidOperationException>(
            () => CorreoCorporativo.NormalizarYValidarAlias(alias));
    }
}
