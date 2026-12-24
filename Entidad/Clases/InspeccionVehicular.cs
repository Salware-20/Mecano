using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Mecano.Entidad.Clases
{
    /// <summary>
    /// Hoja de inspección visual de recepción vinculada a una cita/orden de servicio.
    /// Registra carrocería, kilometraje en recepción, nivel de combustible, estado interior
    /// y marcas de averías geolocalizadas porcentualmente sobre el diagrama de 5 vistas.
    /// </summary>
    public class InspeccionVehicular
    {
        public int InspeccionVehicularId { get; set; }

        public int TallerId { get; set; }

        public int CitaId { get; set; }
        public Cita Cita { get; set; } = null!;

        [Required]
        [MaxLength(30)]
        public string TipoCarroceria { get; set; } = "sedan";

        /// <summary>Odómetro registrado al momento de la recepción/inspección.</summary>
        public int? Kilometraje { get; set; }

        /// <summary>Nivel de combustible en porcentaje (0 a 100).</summary>
        public int NivelCombustiblePorcentaje { get; set; } = 50;

        [MaxLength(150)]
        public string? AsesorNombre { get; set; }

        [MaxLength(1000)]
        public string? ObservacionesGenerales { get; set; }

        public DateTime FechaCreacion { get; set; }

        public DateTime FechaActualizacion { get; set; }

        public ICollection<InspeccionMarca> Marcas { get; set; } = new List<InspeccionMarca>();

        public ICollection<InspeccionInteriorItem> ItemsInterior { get; set; } = new List<InspeccionInteriorItem>();
    }
}
