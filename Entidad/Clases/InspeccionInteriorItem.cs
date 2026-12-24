using System.ComponentModel.DataAnnotations;

namespace Mecano.Entidad.Clases
{
    public enum EstadoItemInspeccion
    {
        Bueno,
        Observacion,
        Malo,
        NoAplica
    }

    /// <summary>
    /// Ítem del checklist de estado interior y recepción del vehículo.
    /// </summary>
    public class InspeccionInteriorItem
    {
        public int InspeccionInteriorItemId { get; set; }

        public int TallerId { get; set; }

        public int InspeccionVehicularId { get; set; }
        public InspeccionVehicular InspeccionVehicular { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string Clave { get; set; } = string.Empty;

        [Required]
        [MaxLength(120)]
        public string Etiqueta { get; set; } = string.Empty;

        public int Orden { get; set; }

        public EstadoItemInspeccion Estado { get; set; } = EstadoItemInspeccion.Bueno;

        [MaxLength(300)]
        public string? Observacion { get; set; }
    }
}
