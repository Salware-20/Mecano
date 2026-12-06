namespace Mecano.Entidad.DTOs.Dashboard
{
    /// <summary>
    /// Ingresos facturados del período agrupados por servicio. Solo considera
    /// citas finalizadas y usa <c>Cita.PrecioAcordado</c>, no el precio actual
    /// del catálogo.
    /// </summary>
    public class IngresoPorServicioDTO
    {
        public int ServicioId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int Citas { get; set; }
        public decimal Ingresos { get; set; }
    }
}
