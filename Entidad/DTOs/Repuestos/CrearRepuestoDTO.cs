using System.ComponentModel.DataAnnotations;

namespace Mecano.Entidad.DTOs.Repuestos
{
    public class CrearRepuestoDTO
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 150 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "El código no puede superar los 50 caracteres.")]
        public string? Codigo { get; set; }

        [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
        public string? Descripcion { get; set; }

        [Range(0, 99999999.99, ErrorMessage = "El costo no puede ser negativo.")]
        public decimal Costo { get; set; }

        [Range(0, 99999999.99, ErrorMessage = "El precio de venta no puede ser negativo.")]
        public decimal PrecioVenta { get; set; }

        [Range(0, 1000000, ErrorMessage = "El stock inicial no puede ser negativo.")]
        public int StockInicial { get; set; }

        [Range(0, 1000000, ErrorMessage = "El stock mínimo no puede ser negativo.")]
        public int StockMinimo { get; set; }
    }
}
