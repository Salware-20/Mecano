using System.Collections.Generic;
using System.Linq;
using Mecano.Entidad.Clases;
using Mecano.Entidad.Constantes;
using Mecano.Entidad.DTOs.Mecanico;
using Mecano.Entidad.DTOs.Repuestos;

namespace Mecano.Entidad.DTOs
{
    /// <summary>
    /// Proyección de lectura completa de una cita, para la pantalla de detalle (/citas/{id}).
    /// Incluye los identificadores y los datos de las entidades relacionadas que la vista
    /// muestra, de modo que la página no tenga que cargar el grafo de entidades.
    /// </summary>
    public class CitaDetalleDTO
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public EstadoCita Estado { get; set; }
        public DateTime FechaCreacion { get; set; }
        public string? NotasAdmin { get; set; }

        // Sucursal donde se atiende la cita
        public int SucursalId { get; set; }
        public string? SucursalNombre { get; set; }
        public bool SucursalActiva { get; set; }

        // Cliente
        public int ClienteId { get; set; }
        public string? ClienteNombre { get; set; }
        public bool ClienteActivo { get; set; }
        public string? ClienteCedula { get; set; }
        public TipoIdentificacion ClienteTipoIdentificacion { get; set; }
        public string? ClienteTelefono { get; set; }
        public string? ClienteCorreo { get; set; }

        // Vehículo
        public int VehiculoId { get; set; }
        public string? VehiculoPlaca { get; set; }
        public string? VehiculoMarca { get; set; }
        public string? VehiculoModelo { get; set; }
        public int VehiculoAnio { get; set; }

        // Servicio
        public int ServicioId { get; set; }
        public string? ServicioNombre { get; set; }
        public int ServicioDuracionMinutos { get; set; }

        /// <summary>Precio actual del catálogo; solo para mostrar opciones de servicio.</summary>
        public decimal ServicioPrecio { get; set; }

        /// <summary>Precio congelado al agendar (o al cambiar de servicio). Base del reporte.</summary>
        public decimal PrecioAcordado { get; set; }

        /// <summary>
        /// El servicio de la cita sigue activo. La UI marca la cita cuando el servicio
        /// fue desactivado después de agendarla (las citas existentes no se cancelan solas).
        /// </summary>
        public bool ServicioActivo { get; set; }

        /// <summary>Mecánicos asignados a la cita (misma especialidad).</summary>
        public List<MecanicoDTO> Mecanicos { get; set; } = new();

        /// <summary>Repuestos asociados, con precio y costo congelados por línea.</summary>
        public List<CitaRepuestoDTO> Repuestos { get; set; } = new();

        /// <summary>Suma de los repuestos cuya línea está marcada para cobrar al cliente.</summary>
        public decimal RepuestosCobrados => Repuestos.Where(r => r.CobrarAlCliente).Sum(r => r.Subtotal);

        /// <summary>Costo de todos los repuestos asociados, se cobren o no.</summary>
        public decimal CostoRepuestos => Repuestos.Sum(r => r.CostoTotal);

        /// <summary>Precio del servicio más repuestos cobrados al cliente.</summary>
        public decimal TotalFacturado => PrecioAcordado + RepuestosCobrados;

        /// <summary>Utilidad bruta estimada: total facturado menos costo de repuestos.</summary>
        public decimal UtilidadBruta => TotalFacturado - CostoRepuestos;
    }
}
