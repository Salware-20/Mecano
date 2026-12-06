using System;

namespace Mecano.Entidad.DTOs.Dashboard
{
    /// <summary>
    /// Ingresos facturados por día del período. Se calculan con la fecha del
    /// servicio (<c>Cita.Fecha</c>) y el precio congelado de la cita.
    /// </summary>
    public class IngresoPorDiaDTO
    {
        public DateTime Fecha { get; set; }
        public int Citas { get; set; }
        public decimal Ingresos { get; set; }

        /// <summary>Etiqueta corta para el eje del gráfico («01/12»).</summary>
        public string Etiqueta => Fecha.ToString("dd/MM");
    }
}
