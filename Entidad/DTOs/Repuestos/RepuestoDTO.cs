namespace Mecano.Entidad.DTOs.Repuestos
{
    /// <summary>Lectura del catálogo de repuestos para la pantalla de administración.</summary>
    public class RepuestoDTO
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Codigo { get; set; }
        public string? Descripcion { get; set; }
        public decimal Costo { get; set; }
        public decimal PrecioVenta { get; set; }
        public int Stock { get; set; }
        public int StockMinimo { get; set; }
        public bool Activo { get; set; }

        public bool BajoStock => Stock <= StockMinimo;
    }
}
