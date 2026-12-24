using System.Collections.Generic;
using System.Threading.Tasks;
using Mecano.Entidad.DTOs.Sucursal;

namespace Mecano.Logica.Interfaces
{
    public interface ISucursalService
    {
        /// <summary>Lista las sucursales del taller actual (o todas para el admin global).</summary>
        Task<List<SucursalDTO>> ListarAsync(bool incluirInactivas = true);

        /// <summary>Lista solo las sucursales activas disponibles para agendar citas.</summary>
        Task<List<SucursalDTO>> ListarActivasAsync();

        Task<SucursalDTO?> ObtenerPorIdAsync(int id);

        /// <summary>
        /// Devuelve la sucursal principal activa del taller. Si el taller aún no tiene
        /// sucursales registradas, crea la sucursal principal implícita.
        /// </summary>
        Task<SucursalDTO> ObtenerOPrincipalAsync();

        Task<int> CrearAsync(CrearSucursalDTO dto);

        Task<bool> ActualizarAsync(ActualizarSucursalDTO dto);

        /// <summary>Baja lógica de la sucursal: deja de estar disponible para nuevas citas.</summary>
        Task<bool> DesactivarAsync(int id);

        Task<bool> ReactivarAsync(int id);
    }
}
