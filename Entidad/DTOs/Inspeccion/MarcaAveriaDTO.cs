using System;

namespace Mecano.Entidad.DTOs.Inspeccion
{
    /// <summary>
    /// Marca de avería posicionada porcentualmente sobre el diagrama de 5 vistas.
    /// </summary>
    public class MarcaAveriaDTO
    {
        public string Id { get; set; } = string.Empty;
        public int Numero { get; set; }
        public string Categoria { get; set; } = "golpe";
        public string CategoriaEtiqueta { get; set; } = "Golpe";
        public string Vista { get; set; } = "Frontal";
        public decimal X { get; set; }
        public decimal Y { get; set; }
        public decimal Tamano { get; set; }
        public string Observacion { get; set; } = string.Empty;
        public DateTime CreadoEn { get; set; }
    }
}
