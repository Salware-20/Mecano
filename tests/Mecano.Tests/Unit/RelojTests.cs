using Mecano.Entidad.Utilidades;

namespace Mecano.Tests.Unit;

public class RelojTests
{
    private sealed class RelojFijo(DateTimeOffset utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }

    private static TimeZoneInfo ZonaTaller() =>
        TimeZoneInfo.CreateCustomTimeZone("Taller", TimeSpan.FromHours(-6), "Taller", "Taller");

    [Fact]
    public void Ahora_usa_la_zona_del_taller_y_no_la_del_servidor()
    {
        var utc = new DateTimeOffset(2026, 12, 6, 20, 40, 30, TimeSpan.Zero);
        IReloj reloj = new RelojTaller(new RelojFijo(utc), ZonaTaller());

        Assert.Equal(new DateTime(2026, 12, 6, 14, 40, 30), reloj.Ahora);
        Assert.Equal(DateTimeKind.Unspecified, reloj.Ahora.Kind);
    }

    [Fact]
    public void Hoy_es_la_fecha_local_aunque_en_utc_ya_sea_el_dia_siguiente()
    {
        // 02:00 UTC del 7 de diciembre son las 20:00 del 6 en el taller.
        var utc = new DateTimeOffset(2026, 12, 7, 2, 0, 0, TimeSpan.Zero);
        IReloj reloj = new RelojTaller(new RelojFijo(utc), ZonaTaller());

        Assert.Equal(new DateTime(2026, 12, 6), reloj.Hoy);
    }

    [Fact]
    public void EtiquetaZona_muestra_el_desplazamiento_vigente()
    {
        var utc = new DateTimeOffset(2026, 12, 6, 20, 40, 30, TimeSpan.Zero);
        IReloj reloj = new RelojTaller(new RelojFijo(utc), ZonaTaller());

        Assert.Equal("Taller (UTC-06:00)", reloj.EtiquetaZona);
    }
}
