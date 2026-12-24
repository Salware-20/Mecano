using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mecano.Entidad.Clases
{
    /// <summary>
    /// Repuesto asociado a una cita. Guarda una instantánea del costo y del precio
    /// de venta vigentes al momento de agregarlo, de modo que una actualización del
    /// catálogo no reescriba la historia financiera.
    /// </summary>
    public class CitaRepuesto
    {
        public int CitaRepuestoId { get; set; }

        public int TallerId { get; set; }

        public int CitaId { get; set; }
        public Cita Cita { get; set; } = null!;

        public int RepuestoId { get; set; }
        public Repuesto Repuesto { get; set; } = null!;

        public int Cantidad { get; set; }

        /// <summary>Precio de venta unitario congelado al agregar la línea.</summary>
        [Column(TypeName = "numeric(10,2)")]
        public decimal PrecioUnitario { get; set; }

        /// <summary>Costo unitario congelado al agregar la línea.</summary>
        [Column(TypeName = "numeric(10,2)")]
        public decimal CostoUnitario { get; set; }

        /// <summary>
        /// Por defecto los repuestos van incluidos en el precio acordado del servicio
        /// y no se cobran aparte. Al marcarlo, el repuesto suma al total facturado.
        /// </summary>
        public bool CobrarAlCliente { get; set; }

        public DateTime FechaAgregado { get; set; }

        [NotMapped]
        public decimal Subtotal => Cantidad * PrecioUnitario;

        [NotMapped]
        public decimal CostoTotal => Cantidad * CostoUnitario;
    }
}
