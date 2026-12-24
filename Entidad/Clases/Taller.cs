using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Mecano.Entidad.Clases
{
    /// <summary>
    /// Taller (tenant) del sistema. Cada taller tiene sus propios datos aislados
    /// lógicamente y su propia zona horaria de operación.
    /// </summary>
    public class Taller
    {
        public int TallerId { get; set; }

        [Required]
        [MaxLength(150)]
        public string Nombre { get; set; } = string.Empty;

        /// <summary>Identificador IANA de la zona horaria del taller (p. ej. America/Costa_Rica).</summary>
        [Required]
        [MaxLength(100)]
        public string ZonaHoraria { get; set; } = "America/Costa_Rica";

        public bool Activo { get; set; } = true;

        public DateTime FechaCreacion { get; set; }

        public ICollection<Sucursal> Sucursales { get; } = new List<Sucursal>();
    }
}
