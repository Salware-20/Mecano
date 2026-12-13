using System;
using System.Collections.Generic;

namespace Mecano.Entidad.DTOs.Inspeccion
{
    /// <summary>
    /// Contrato completo de lectura/estado de la hoja de inspección vinculada a una cita.
    /// </summary>
    public class InspeccionVehicularDTO
    {
        public int? InspeccionId { get; set; }
        public int CitaId { get; set; }
        public string OrdenServicio { get; set; } = string.Empty;
        public int VehiculoId { get; set; }
        public string VehiculoPlaca { get; set; } = string.Empty;
        public string VehiculoDescripcion { get; set; } = string.Empty;
        public string TipoCarroceria { get; set; } = "sedan";
        public int? Kilometraje { get; set; }
        public int NivelCombustiblePorcentaje { get; set; } = 50;
        public string AsesorNombre { get; set; } = string.Empty;
        public string ObservacionesGenerales { get; set; } = string.Empty;
        public DateTime? FechaCreacion { get; set; }
        public DateTime? FechaActualizacion { get; set; }
        public bool TieneInspeccionGuardada { get; set; }
        public bool CitaEditable { get; set; }

        public List<MarcaAveriaDTO> Marcas { get; set; } = new();
        public List<ItemInteriorInspeccionDTO> ChecklistInterior { get; set; } = new();
    }
}
