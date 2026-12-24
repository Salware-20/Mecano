using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mecano.Entidad.Clases
{
    /// <summary>
    /// Artículo de inventario que puede asociarse a una cita. El costo y el precio
    /// de venta son los del catálogo; la cita guarda una copia congelada de ambos
    /// en <see cref="CitaRepuesto"/> para que los cambios posteriores no alteren
    /// el historial ni los reportes.
    /// </summary>
    public class Repuesto
    {
        public int RepuestoId { get; set; }

        public int TallerId { get; set; }

        [Required]
        [MaxLength(150)]
        public string Nombre { get; set; } = string.Empty;

        /// <summary>Código interno o SKU. Es opcional, pero cuando existe es único.</summary>
        [MaxLength(50)]
        public string? Codigo { get; set; }

        [MaxLength(500)]
        public string? Descripcion { get; set; }

        /// <summary>Costo de compra al proveedor. Se usa para calcular la utilidad bruta.</summary>
        [Column(TypeName = "numeric(10,2)")]
        public decimal Costo { get; set; }

        /// <summary>Precio de venta al cliente. Puede ser cero si el taller lo obsequia.</summary>
        [Column(TypeName = "numeric(10,2)")]
        public decimal PrecioVenta { get; set; }

        /// <summary>Existencias actuales. Nunca debe quedar en negativo.</summary>
        public int Stock { get; set; }

        /// <summary>Umbral para resaltar el repuesto como «bajo stock» en el catálogo.</summary>
        public int StockMinimo { get; set; }

        public bool Activo { get; set; } = true;

        public DateTime FechaCreacion { get; set; }

        public DateTime? FechaActualizacion { get; set; }

        /// <summary>Líneas de citas que usaron o reservaron este repuesto.</summary>
        public ICollection<CitaRepuesto> Citas { get; } = new List<CitaRepuesto>();
    }
}
