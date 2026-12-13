using System.Collections.Generic;
using System.Threading.Tasks;
using Mecano.Entidad.Constantes;
using Mecano.Entidad.DTOs.Repuestos;

namespace Mecano.Logica.Interfaces
{
    public interface IRepuestoService
    {
        /// <summary>
        /// Catálogo con búsqueda por nombre/código. Los filtros se aplican en la
        /// consulta para no traer inventario completo cuando no hace falta.
        /// </summary>
        Task<List<RepuestoDTO>> ObtenerTodosAsync(
            FiltroActivo filtro = FiltroActivo.Activos,
            string? termino = null,
            bool soloBajoStock = false);

        /// <summary>Repuestos activos con existencias, para asociarlos a una cita.</summary>
        Task<List<RepuestoDTO>> ObtenerDisponiblesAsync();

        Task<RepuestoDTO?> ObtenerPorIdAsync(int id);

        Task<int> CrearAsync(CrearRepuestoDTO dto);

        Task<bool> ActualizarAsync(ActualizarRepuestoDTO dto);

        /// <summary>Baja lógica: conserva las líneas históricas de las citas.</summary>
        Task<bool> DesactivarAsync(int id);

        Task<bool> ReactivarAsync(int id);

        /// <summary>Ajuste manual de existencias con motivo auditado.</summary>
        Task<int> AjustarStockAsync(AjusteStockDTO dto);
    }
}
