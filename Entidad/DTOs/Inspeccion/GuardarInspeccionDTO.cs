using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Mecano.Entidad.Clases;

namespace Mecano.Entidad.DTOs.Inspeccion
{
    public class GuardarMarcaAveriaDTO
    {
        [MaxLength(40)]
        public string Id { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Categoria { get; set; } = "golpe";

        public decimal X { get; set; }
        public decimal Y { get; set; }
        public decimal Tamano { get; set; }

        [MaxLength(500)]
        public string? Observacion { get; set; }

        public DateTime? CreadoEn { get; set; }
    }

    public class GuardarItemInteriorDTO
    {
        [Required]
        [MaxLength(50)]
        public string Clave { get; set; } = string.Empty;

        [MaxLength(120)]
        public string? Etiqueta { get; set; }

        public EstadoItemInspeccion Estado { get; set; } = EstadoItemInspeccion.Bueno;

        [MaxLength(300)]
        public string? Observacion { get; set; }
    }

    public class GuardarInspeccionDTO
    {
        [Range(1, int.MaxValue)]
        public int CitaId { get; set; }

        [Required]
        [MaxLength(30)]
        public string TipoCarroceria { get; set; } = "sedan";

        [Range(0, 9999999, ErrorMessage = "El kilometraje no puede ser negativo.")]
        public int? Kilometraje { get; set; }

        [Range(0, 100, ErrorMessage = "El nivel de combustible debe estar entre 0% y 100%.")]
        public int NivelCombustiblePorcentaje { get; set; } = 50;

        [MaxLength(150)]
        public string? AsesorNombre { get; set; }

        [MaxLength(1000)]
        public string? ObservacionesGenerales { get; set; }

        public List<GuardarMarcaAveriaDTO> Marcas { get; set; } = new();
        public List<GuardarItemInteriorDTO> ChecklistInterior { get; set; } = new();
    }
}
