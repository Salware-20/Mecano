using System;

namespace Mecano.Entidad.Utilidades
{
    /// <summary>
    /// Reloj de negocio del taller. Devuelve la hora local de la zona horaria
    /// configurada para la instalación (no la del servidor ni la del navegador),
    /// de modo que una cita creada a las 23:30 en Costa Rica no amanezca con la
    /// fecha del día siguiente porque el host está en UTC.
    ///
    /// La hora devuelta es "de pared" y tiene <see cref="DateTimeKind.Unspecified"/>:
    /// es la misma convención que usan <c>Cita.Fecha</c>, <c>HoraInicio</c> y los
    /// sellos de auditoría. No se debe convertir de nuevo a UTC al persistirla.
    /// </summary>
    public interface IReloj
    {
        /// <summary>Fecha y hora actuales en la zona horaria del taller.</summary>
        DateTime Ahora { get; }

        /// <summary>Fecha actual del taller (medianoche local).</summary>
        DateTime Hoy => Ahora.Date;

        /// <summary>Identificador y desplazamiento de la zona, para etiquetar reportes.</summary>
        string EtiquetaZona { get; }
    }

    /// <summary>
    /// Implementación de <see cref="IReloj"/> basada en <see cref="TimeProvider"/> y
    /// una zona IANA/Windows resuelta por <see cref="TimeZoneInfo"/>.
    /// </summary>
    public sealed class RelojTaller : IReloj
    {
        private readonly TimeProvider _timeProvider;
        private readonly TimeZoneInfo _zona;

        public RelojTaller(TimeProvider timeProvider, TimeZoneInfo zona)
        {
            _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
            _zona = zona ?? throw new ArgumentNullException(nameof(zona));
        }

        public DateTime Ahora =>
            TimeZoneInfo.ConvertTimeFromUtc(_timeProvider.GetUtcNow().UtcDateTime, _zona);

        public string EtiquetaZona
        {
            get
            {
                var offset = _zona.GetUtcOffset(_timeProvider.GetUtcNow());
                var signo = offset < TimeSpan.Zero ? "-" : "+";
                var absoluto = offset.Duration();
                return $"{_zona.Id} (UTC{signo}{absoluto.Hours:00}:{absoluto.Minutes:00})";
            }
        }
    }
}
