using System;
using Mecano.Entidad.Clases;

namespace Mecano.Entidad.DTOs.Reportes
{
    /// <summary>
    /// Fila del reporte financiero y del CSV. Incluye solo los datos necesarios
    /// para conciliar citas y montos; no expone cédula, teléfono ni correo.
    /// </summary>
    public class CitaReporteDTO
    {
        public int CitaId { get; set; }
        public DateTime Fecha { get; set; }
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string VehiculoDescripcion { get; set; } = string.Empty;
        public string VehiculoPlaca { get; set; } = string.Empty;
        public string ServicioNombre { get; set; } = string.Empty;
        public string MecanicosNombres { get; set; } = string.Empty;
        public EstadoCita Estado { get; set; }
        public decimal PrecioAcordado { get; set; }
    }
}
