using Mecano.Entidad.Utilidades;

namespace Mecano.Tests.Unit;

public class HorarioAtencionTests
{
    [Fact]
    public void El_horario_es_de_ocho_a_seis()
    {
        Assert.Equal(new TimeOnly(8, 0), HorarioAtencion.Apertura);
        Assert.Equal(new TimeOnly(18, 0), HorarioAtencion.Cierre);
    }

    [Fact]
    public void Hay_600_minutos_por_mecanico_en_un_dia_laboral()
    {
        Assert.Equal(600, HorarioAtencion.MinutosPorDia);
    }

    [Theory]
    [InlineData(2026, 12, 6, true)]   // domingo
    [InlineData(2026, 12, 7, false)]  // lunes
    [InlineData(2026, 12, 12, false)] // sábado
    public void Solo_el_domingo_es_dia_no_laboral(int anio, int mes, int dia, bool esperado)
    {
        Assert.Equal(esperado, HorarioAtencion.EsDiaNoLaboral(new DateTime(anio, mes, dia)));
    }
}
