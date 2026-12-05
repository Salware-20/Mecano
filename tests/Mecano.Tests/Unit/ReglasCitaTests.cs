using Mecano.Entidad.Utilidades;

namespace Mecano.Tests.Unit;

public class ReglasCitaTests
{
    private static readonly DateTime Ahora = new(2026, 12, 3, 8, 0, 0);

    [Fact]
    public void InicioProgramado_combina_la_fecha_con_la_hora()
    {
        var inicio = ReglasCita.InicioProgramado(
            new DateTime(2026, 12, 3, 18, 45, 0),
            new TimeOnly(10, 30));

        Assert.Equal(new DateTime(2026, 12, 3, 10, 30, 0), inicio);
    }

    [Theory]
    [InlineData(24, 0, 0, false)]   // exactamente 24 h: todavía no es tardía
    [InlineData(23, 59, 59, true)]  // un segundo menos: tardía
    [InlineData(24, 0, 1, false)]   // un segundo más: no es tardía
    [InlineData(48, 0, 0, false)]
    [InlineData(-1, 0, 0, true)]    // la cita ya comenzó
    public void EsCancelacionTardia_respeta_el_limite_estricto_de_24_horas(
        int horas, int minutos, int segundos, bool esperado)
    {
        var inicio = Ahora.AddHours(horas).AddMinutes(minutos).AddSeconds(segundos);

        Assert.Equal(esperado, ReglasCita.EsCancelacionTardia(inicio, Ahora));
    }

    [Fact]
    public void Cancelar_en_el_mismo_instante_del_inicio_es_tardio()
    {
        Assert.True(ReglasCita.EsCancelacionTardia(Ahora, Ahora));
    }
}
