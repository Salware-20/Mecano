using System;
using System.Collections.Generic;

namespace Mecano.Entidad.DTOs.Dashboard
{
    /// <summary>
    /// Lectura agregada de un período (semana o mes en curso) que alimenta los gráficos
    /// del panel de control: distribución de citas por estado y carga por mecánico.
    /// </summary>
    public class ResumenPeriodoDTO
    {
        public DateTime Inicio { get; set; }
        public DateTime Fin { get; set; }

        /// <summary>Total de citas del período (incluye canceladas; el donut las muestra).</summary>
        public int TotalCitas { get; set; }

        /// <summary>Un elemento por cada EstadoCita (orden del enum), aunque quede en 0.</summary>
        public List<EstadoConteoDTO> Conteos { get; set; } = new();

        /// <summary>
        /// Mecánicos activos ordenados por minutos descendentes; los de 0 también aparecen.
        /// Solo citas no canceladas (coherente con la ocupación del día).
        /// </summary>
        public List<CargaMecanicoDTO> CargaMecanicos { get; set; } = new();

        // ~~~ Reporte financiero (precio congelado de la cita) ~~~
        // Facturado = citas Finalizado. Proyectado = Pendiente + Confirmado + EnProceso.
        // Cancelado = citas Cancelado (no es ingreso; se muestra como no realizado).

        /// <summary>
        /// Ingresos facturados del período: <c>PrecioAcordado</c> de las citas
        /// finalizadas más los repuestos marcados para cobrar al cliente.
        /// </summary>
        public decimal IngresosFacturados { get; set; }

        /// <summary>Parte de <see cref="IngresosFacturados"/> que corresponde solo al servicio.</summary>
        public decimal IngresosServiciosFacturados { get; set; }

        /// <summary>Parte de <see cref="IngresosFacturados"/> que corresponde a repuestos cobrados.</summary>
        public decimal RepuestosCobrados { get; set; }

        /// <summary>Costo de todos los repuestos de las citas finalizadas del período.</summary>
        public decimal CostoRepuestos { get; set; }

        /// <summary>Utilidad bruta = ingresos facturados − costo de repuestos.</summary>
        public decimal UtilidadBruta { get; set; }

        /// <summary>Utilidad bruta como porcentaje de los ingresos facturados; 0 si no hay ingresos.</summary>
        public decimal MargenBruto { get; set; }

        /// <summary>
        /// Ingresos proyectados: <c>PrecioAcordado</c> de las citas activas más los
        /// repuestos marcados para cobrar.
        /// </summary>
        public decimal IngresosProyectados { get; set; }

        /// <summary>Parte de <see cref="IngresosProyectados"/> que corresponde a repuestos cobrados.</summary>
        public decimal RepuestosProyectados { get; set; }

        /// <summary>
        /// Monto no realizado de las citas canceladas (servicio más repuestos marcados
        /// para cobrar). No es un ingreso ni un costo devengado.
        /// </summary>
        public decimal MontoNoRealizado { get; set; }

        public int CitasFacturadas { get; set; }
        public int CitasProyectadas { get; set; }
        public int CitasCanceladas { get; set; }

        /// <summary>Ingresos facturados / citas finalizadas; 0 si no hay finalizadas.</summary>
        public decimal TicketPromedio { get; set; }

        /// <summary>Servicios con ingresos facturados, ordenados de mayor a menor.</summary>
        public List<IngresoPorServicioDTO> IngresosPorServicio { get; set; } = new();

        /// <summary>Ingresos facturados por fecha del servicio, en orden ascendente.</summary>
        public List<IngresoPorDiaDTO> IngresosPorDia { get; set; } = new();

        /// <summary>Repuestos usados en citas finalizadas, ordenados por utilidad descendente.</summary>
        public List<ResumenRepuestoDTO> RepuestosDelPeriodo { get; set; } = new();
    }
}
