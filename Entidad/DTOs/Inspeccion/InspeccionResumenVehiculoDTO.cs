using System;
using Mecano.Entidad.Clases;

namespace Mecano.Entidad.DTOs.Inspeccion
{
    public class InspeccionResumenVehiculoDTO
    {
        public int CitaId { get; set; }
        public DateTime FechaCita { get; set; }
        public string? ServicioNombre { get; set; }
        public EstadoCita EstadoCita { get; set; }
        public string TipoCarroceria { get; set; } = "sedan";
        public int? Kilometraje { get; set; }
        public int NivelCombustiblePorcentaje { get; set; }
        public int TotalAverias { get; set; }
        public int ItemsInteriorConHallazgo { get; set; }
        public DateTime FechaActualizacion { get; set; }
        public string? AsesorNombre { get; set; }
    }
}
