using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mecano.Entidad.Clases
{
    public enum EstadoCita
    {
        Pendiente,
        Confirmado,
        EnProceso,
        Finalizado,
        Cancelado
    }

    public class Cita
    {
        public int CitaId { get; set; }

        public int TallerId { get; set; }

        /// <summary>Sucursal donde se atiende la cita. Obligatoria; por defecto la principal.</summary>
        public int SucursalId { get; set; }
        public Sucursal Sucursal { get; set; } = null!;
        
        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; } = null!;
        
        public int VehiculoId { get; set; }
        public Vehiculo Vehiculo { get; set; } = null!;
        
        public int ServicioId { get; set; }
        public Servicio Servicio { get; set; } = null!;

        /// <summary>
        /// Precio del servicio congelado al agendar la cita. No se recalcula cuando
        /// cambia <see cref="Servicio.Precio"/>; solo se actualiza si la cita cambia
        /// de servicio. Es la base del reporte financiero.
        /// </summary>
        [Column(TypeName = "numeric(10,2)")]
        public decimal PrecioAcordado { get; set; }

        // Relación N:M: una cita puede tener varios mecánicos de la misma especialidad.
        public ICollection<CitaMecanico> CitaMecanicos { get; set; } = new List<CitaMecanico>();

        /// <summary>
        /// Repuestos asociados a la cita. Cada línea conserva su propio costo y precio
        /// congelados y decide si se cobra al cliente.
        /// </summary>
        public ICollection<CitaRepuesto> Repuestos { get; } = new List<CitaRepuesto>();

        public DateTime Fecha { get; set; }
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        
        public EstadoCita Estado { get; set; } = EstadoCita.Pendiente;
        public DateTime FechaCreacion { get; set; }
        
        [MaxLength(1000)]
        public string? NotasAdmin { get; set; }
        
        public ICollection<NotificacionLog> Notificaciones { get; } = new List<NotificacionLog>();

        public InspeccionVehicular? Inspeccion { get; set; }
        
        public bool OverlapsWith(TimeOnly otherStart, TimeOnly otherEnd) => HoraInicio < otherEnd && otherStart < HoraFin;
        
        public bool EstaActiva() => Estado != EstadoCita.Cancelado && Estado != EstadoCita.Finalizado;
    }
}
