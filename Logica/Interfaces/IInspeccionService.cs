using System.Collections.Generic;
using System.Threading.Tasks;
using Mecano.Entidad.DTOs.Inspeccion;

namespace Mecano.Logica.Interfaces;

public interface IInspeccionService
{
    /// <summary>
    /// Obtiene la hoja de inspección de una cita. Si aún no existe una guardada,
    /// devuelve un borrador pre-poblado con los datos reales del vehículo y la cita.
    /// Si <paramref name="mecanicoId"/> tiene valor, exige que el mecánico esté
    /// asignado a la cita; si no lo está o la cita no existe, devuelve null.
    /// </summary>
    Task<InspeccionVehicularDTO?> ObtenerPorCitaAsync(int citaId, int? mecanicoId = null);

    /// <summary>
    /// Crea o actualiza la hoja de inspección asociada a una cita. Valida acceso,
    /// estado editable de la cita, coordenadas, categorías y sincroniza el odómetro
    /// del vehículo cuando se informa un kilometraje válido.
    /// </summary>
    Task<InspeccionVehicularDTO> GuardarAsync(GuardarInspeccionDTO dto, int? mecanicoId = null);

    /// <summary>
    /// Historial resumido de inspecciones registradas en las citas de un vehículo,
    /// ordenado de la cita más reciente a la más antigua.
    /// </summary>
    Task<List<InspeccionResumenVehiculoDTO>> ObtenerResumenPorVehiculoAsync(int vehiculoId);
}
