using System;

namespace Mecano.Entidad.DTOs.Sucursal
{
    public class SucursalDTO
    {
        public int SucursalId { get; set; }
        public int TallerId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public bool EsPrincipal { get; set; }
        public bool Activa { get; set; }
        public DateTime FechaCreacion { get; set; }
    }
}
