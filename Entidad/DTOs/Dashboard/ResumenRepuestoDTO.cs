namespace Mecano.Entidad.DTOs.Dashboard
{
    /// <summary>
    /// Uso de un repuesto en las citas finalizadas del período. Sirve para conciliar
    /// inventario y utilidad sin exponer el detalle línea por línea de cada cita.
    /// </summary>
    public class ResumenRepuestoDTO
    {
        public int RepuestoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal Cobrado { get; set; }
        public decimal Costo { get; set; }
        public decimal Utilidad => Cobrado - Costo;
    }
}
