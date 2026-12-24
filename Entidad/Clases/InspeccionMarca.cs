using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mecano.Entidad.Clases
{
    /// <summary>
    /// Marca individual de avería registrada sobre el plano técnico del vehículo
    /// usando coordenadas relativas en porcentaje (0..100).
    /// </summary>
    public class InspeccionMarca
    {
        public int InspeccionMarcaId { get; set; }

        public int TallerId { get; set; }

        public int InspeccionVehicularId { get; set; }
        public InspeccionVehicular InspeccionVehicular { get; set; } = null!;

        [Required]
        [MaxLength(40)]
        public string CodigoMarca { get; set; } = string.Empty;

        public int Orden { get; set; }

        [Required]
        [MaxLength(20)]
        public string Categoria { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Vista { get; set; } = string.Empty;

        [Column(TypeName = "numeric(5,2)")]
        public decimal PosX { get; set; }

        [Column(TypeName = "numeric(5,2)")]
        public decimal PosY { get; set; }

        [Column(TypeName = "numeric(5,2)")]
        public decimal Tamano { get; set; }

        [MaxLength(500)]
        public string? Observacion { get; set; }

        public DateTime CreadoEn { get; set; }
    }
}
