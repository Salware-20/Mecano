namespace Mecano.Entidad.DTOs.Repuestos
{
    /// <summary>
    /// Proyección mínima para la vista del mecánico: qué repuesto y cuántos,
    /// sin precios, costos ni datos comerciales.
    /// </summary>
    public class CitaRepuestoMecanicoDTO
    {
        public int RepuestoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Codigo { get; set; }
        public int Cantidad { get; set; }
    }
}
