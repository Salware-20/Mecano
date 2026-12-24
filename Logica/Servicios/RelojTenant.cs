using System.Collections.Concurrent;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;

namespace Mecano.Logica.Servicios
{
    /// <summary>
    /// Reloj que usa la zona horaria del taller del usuario actual (claim ZonaHoraria)
    /// y cae a la zona configurada por defecto cuando no hay taller o el id es inválido.
    /// </summary>
    public sealed class RelojTenant : IReloj
    {
        private static readonly ConcurrentDictionary<string, TimeZoneInfo> Cache = new();

        private readonly TimeProvider _timeProvider;
        private readonly RelojTaller _porDefecto;
        private readonly ITallerContext _contexto;

        public RelojTenant(TimeProvider timeProvider, RelojTaller porDefecto, ITallerContext contexto)
        {
            _timeProvider = timeProvider;
            _porDefecto = porDefecto;
            _contexto = contexto;
        }

        private IReloj Efectivo
        {
            get
            {
                var id = _contexto.ZonaHoraria;
                if (string.IsNullOrWhiteSpace(id))
                    return _porDefecto;

                try
                {
                    var zona = Cache.GetOrAdd(id, static z => TimeZoneInfo.FindSystemTimeZoneById(z));
                    return new RelojTaller(_timeProvider, zona);
                }
                catch
                {
                    return _porDefecto;
                }
            }
        }

        public System.DateTime Ahora => Efectivo.Ahora;

        public string EtiquetaZona => Efectivo.EtiquetaZona;
    }
}
