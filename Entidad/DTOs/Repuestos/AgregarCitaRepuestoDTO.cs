using System.ComponentModel.DataAnnotations;

namespace Mecano.Entidad.DTOs.Repuestos
{
    public class AgregarCitaRepuestoDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "Seleccione un repuesto.")]
        public int RepuestoId { get; set; }

        [Range(1, 1000000, ErrorMessage = "La cantidad debe ser al menos 1.")]
        public int Cantidad { get; set; } = 1;

        /// <summary>Por defecto el repuesto va incluido en el precio del servicio.</summary>
        public bool CobrarAlCliente { get; set; }
    }
}
