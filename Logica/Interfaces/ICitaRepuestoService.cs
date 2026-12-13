using System.Collections.Generic;
using System.Threading.Tasks;
using Mecano.Entidad.DTOs.Repuestos;

namespace Mecano.Logica.Interfaces
{
    /// <summary>
    /// Operaciones sobre los repuestos asociados a una cita. Cada alta descuenta
    /// stock de forma atómica; cada baja o reducción lo devuelve.
    /// </summary>
    public interface ICitaRepuestoService
    {
        Task<List<CitaRepuestoDTO>> ObtenerPorCitaAsync(int citaId);

        Task<CitaRepuestoDTO> AgregarAsync(int citaId, AgregarCitaRepuestoDTO dto);

        /// <summary>Cambia la cantidad y ajusta el stock por la diferencia.</summary>
        Task<bool> ActualizarCantidadAsync(int citaId, int citaRepuestoId, int nuevaCantidad);

        /// <summary>Marca o desmarca la línea para cobrarla aparte del precio del servicio.</summary>
        Task<bool> ActualizarCobroAsync(int citaId, int citaRepuestoId, bool cobrarAlCliente);

        Task<bool> QuitarAsync(int citaId, int citaRepuestoId);
    }
}
