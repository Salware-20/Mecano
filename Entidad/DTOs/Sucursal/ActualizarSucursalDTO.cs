using System.ComponentModel.DataAnnotations;
using Mecano.Entidad.Utilidades;

namespace Mecano.Entidad.DTOs.Sucursal
{
    public class ActualizarSucursalDTO
    {
        public int SucursalId { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150)]
        [RegularExpression(Patrones.Nombre, ErrorMessage = Patrones.MensajeNombre)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Direccion { get; set; }

        [StringLength(20)]
        [Phone(ErrorMessage = Patrones.MensajeTelefonoFormato)]
        public string? Telefono { get; set; }
    }
}
