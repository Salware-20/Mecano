using System;
using Mecano.Entidad.Clases;

namespace Mecano.Entidad.DTOs.Reportes
{
    /// <summary>
    /// Fila del reporte financiero y del CSV. Incluye solo los datos necesarios
    /// para conciliar citas y montos; no expone cédula, teléfono ni correo.
    /// </summary>
    public class CitaReporteDTO
    {
        public int CitaId { get; set; }
        public DateTime Fecha { get; set; }
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string VehiculoDescripcion { get; set; } = string.Empty;
        public string VehiculoPlaca { get; set; } = string.Empty;
        public string ServicioNombre { get; set; } = string.Empty;
        public string MecanicosNombres { get; set; } = string.Empty;
        public EstadoCita Estado { get; set; }
        public decimal PrecioAcordado { get; set; }

        /// <summary>Resumen legible de las líneas de repuesto, con su cantidad y si se cobraron.</summary>
        public string RepuestosDetalle { get; set; } = string.Empty;

        /// <summary>Repuestos de la cita marcados para cobrar al cliente.</summary>
        public decimal RepuestosCobrados { get; set; }

        /// <summary>Costo de todos los repuestos de la cita (se cobren o no).</summary>
        public decimal CostoRepuestos { get; set; }

        /// <summary>Precio acordado más repuestos cobrados.</summary>
        public decimal TotalFacturado { get; set; }

        /// <summary>Total facturado menos costo de repuestos. No descuenta mano de obra ni gastos.</summary>
        public decimal UtilidadBruta { get; set; }
    }
}
