using System;
using System.ComponentModel.DataAnnotations;

namespace Mecano.Entidad.Clases
{
    /// <summary>
    /// Sucursal de un taller. La sucursal principal es la base implícita del taller;
    /// las adicionales son opcionales. Cerrar una sucursal es baja lógica (Activa = false):
    /// no se elimina y las citas históricas conservan su sucursal.
    /// </summary>
    public class Sucursal
    {
        public int SucursalId { get; set; }

        public int TallerId { get; set; }
        public Taller Taller { get; set; } = null!;

        [Required]
        [MaxLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Direccion { get; set; }

        [MaxLength(20)]
        public string? Telefono { get; set; }

        public bool EsPrincipal { get; set; }

        public bool Activa { get; set; } = true;

        public DateTime FechaCreacion { get; set; }
    }
}
