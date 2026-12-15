using Mecano.Entidad.Clases;

namespace Mecano.Entidad.DTOs.Inspeccion
{
    public class ItemInteriorInspeccionDTO
    {
        public string Clave { get; set; } = string.Empty;
        public string Etiqueta { get; set; } = string.Empty;
        public int Orden { get; set; }
        public EstadoItemInspeccion Estado { get; set; } = EstadoItemInspeccion.Bueno;
        public string Observacion { get; set; } = string.Empty;
    }
}
