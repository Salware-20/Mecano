using Mecano.Entidad.Constantes;
using Mecano.Entidad.Utilidades;

namespace Mecano.Tests.Unit;

public class FormatosTests
{
    [Theory]
    [InlineData("1-0111-0111", "101110111")]
    [InlineData(" 8888 8888 ", "88888888")]
    [InlineData("１２３", "")]
    [InlineData(null, "")]
    public void SoloDigitos_conserva_unicamente_ascii_0_a_9(string? entrada, string esperado)
    {
        Assert.Equal(esperado, Formatos.SoloDigitos(entrada));
    }

    [Fact]
    public void CedulaNacional_formatea_el_grupo_1_4_4()
    {
        Assert.Equal("1-0111-0111", Formatos.CedulaNacional("101110111"));
    }

    [Fact]
    public void CedulaNacional_devuelve_el_original_si_no_tiene_9_digitos()
    {
        Assert.Equal("1234", Formatos.CedulaNacional("1234"));
    }

    [Theory]
    [InlineData("1-0111-0111", "101110111")]
    [InlineData("101110111", "101110111")]
    public void NormalizarIdentificacion_nacional_exige_9_digitos(string entrada, string esperado)
    {
        Assert.Equal(esperado, Formatos.NormalizarIdentificacion(entrada, TipoIdentificacion.Nacional));
    }

    [Fact]
    public void NormalizarIdentificacion_nacional_rechaza_otro_largo()
    {
        Assert.Throws<InvalidOperationException>(
            () => Formatos.NormalizarIdentificacion("10111011", TipoIdentificacion.Nacional));
    }

    [Theory]
    [InlineData("1-2345-6789-01")]
    [InlineData("123456789012")]
    public void NormalizarIdentificacion_dimex_acepta_11_o_12_digitos(string entrada)
    {
        var resultado = Formatos.NormalizarIdentificacion(entrada, TipoIdentificacion.Dimex);

        Assert.Equal(Formatos.SoloDigitos(entrada), resultado);
        Assert.InRange(resultado.Length, 11, 12);
    }

    [Theory]
    [InlineData("1234567890")]
    [InlineData("1234567890123")]
    public void NormalizarIdentificacion_dimex_rechaza_largos_fuera_de_rango(string entrada)
    {
        Assert.Throws<InvalidOperationException>(
            () => Formatos.NormalizarIdentificacion(entrada, TipoIdentificacion.Dimex));
    }

    [Fact]
    public void NormalizarIdentificacion_pasaporte_recorta_y_conserva_mayusculas()
    {
        Assert.Equal("AB123", Formatos.NormalizarIdentificacion("  AB123  ", TipoIdentificacion.Pasaporte));
    }

    [Fact]
    public void NormalizarIdentificacion_pasaporte_rechaza_mas_de_20_caracteres()
    {
        var pasaporte = new string('A', 21);

        Assert.Throws<InvalidOperationException>(
            () => Formatos.NormalizarIdentificacion(pasaporte, TipoIdentificacion.Pasaporte));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void NormalizarIdentificacion_rechaza_valores_vacios(string? entrada)
    {
        Assert.Throws<InvalidOperationException>(
            () => Formatos.NormalizarIdentificacion(entrada, TipoIdentificacion.Nacional));
    }

    [Fact]
    public void FormatearIdentificacion_formatea_nacional_y_deja_pasaporte_crudo()
    {
        Assert.Equal("1-0111-0111", Formatos.FormatearIdentificacion("101110111", TipoIdentificacion.Nacional));
        Assert.Equal("AB123", Formatos.FormatearIdentificacion(" AB123 ", TipoIdentificacion.Pasaporte));
    }

    [Fact]
    public void Telefono_formatea_el_grupo_4_4()
    {
        Assert.Equal("8888-8888", Formatos.Telefono("88888888"));
    }

    [Fact]
    public void Telefono_devuelve_el_original_si_no_tiene_8_digitos()
    {
        Assert.Equal("8888-888", Formatos.Telefono("8888-888"));
    }

    [Theory]
    [InlineData("abc-123", "ABC123")]
    [InlineData(" ABC 123 ", "ABC123")]
    [InlineData("ábc-123", "BC123")]
    public void NormalizarPlaca_quita_separadores_y_pasa_a_mayusculas_ascii(string entrada, string esperado)
    {
        Assert.Equal(esperado, Formatos.NormalizarPlaca(entrada));
    }

    [Fact]
    public void Placa_formatea_el_grupo_3_3()
    {
        Assert.Equal("ABC-123", Formatos.Placa("abc123"));
    }

    [Fact]
    public void Placa_devuelve_el_original_si_no_tiene_6_caracteres()
    {
        Assert.Equal("ABC-12", Formatos.Placa("ABC-12"));
    }

    [Theory]
    [InlineData(0, "₡0")]
    [InlineData(35000, "₡35.000")]
    [InlineData(35000.5, "₡35.000,50")]
    [InlineData(1234.5, "₡1.234,50")]
    public void Moneda_usa_punto_de_miles_y_coma_decimal(decimal monto, string esperado)
    {
        Assert.Equal(esperado, Formatos.Moneda(monto));
    }

    [Theory]
    [InlineData(0, "0 minutos")]
    [InlineData(-5, "0 minutos")]
    [InlineData(1, "1 minuto")]
    [InlineData(45, "45 minutos")]
    [InlineData(60, "1 hora")]
    [InlineData(61, "1 hora 1 minuto")]
    [InlineData(90, "1 hora 30 minutos")]
    [InlineData(120, "2 horas")]
    public void Duracion_se_presenta_en_espanol_legible(int minutos, string esperado)
    {
        Assert.Equal(esperado, Formatos.Duracion(minutos));
    }

    [Fact]
    public void FechaHora_incluye_segundos_y_usa_doce_horas_en_espanol()
    {
        Assert.Equal("06/12/2026 02:40:30 p. m.", Formatos.FechaHora(new DateTime(2026, 12, 6, 14, 40, 30)));
        Assert.Equal("06/12/2026 12:05:07 a. m.", Formatos.FechaHora(new DateTime(2026, 12, 6, 0, 5, 7)));
    }

    [Fact]
    public void FechaHoraConZona_agrega_la_etiqueta_del_taller()
    {
        Assert.Equal(
            "06/12/2026 02:40:30 p. m. (America/Costa_Rica (UTC-06:00))",
            Formatos.FechaHoraConZona(
                new DateTime(2026, 12, 6, 14, 40, 30),
                "America/Costa_Rica (UTC-06:00)"));
    }
}
