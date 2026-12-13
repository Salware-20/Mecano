namespace Mecano.Entidad.DTOs.Repuestos
{
    /// <summary>Línea de repuesto en una cita, con los montos congelados de la línea.</summary>
    public class CitaRepuestoDTO
    {
        public int Id { get; set; }
        public int RepuestoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Codigo { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal CostoUnitario { get; set; }
        public bool CobrarAlCliente { get; set; }
        public bool RepuestoActivo { get; set; }
        public int StockActual { get; set; }

        public decimal Subtotal => Cantidad * PrecioUnitario;
        public decimal CostoTotal => Cantidad * CostoUnitario;
    }
}
