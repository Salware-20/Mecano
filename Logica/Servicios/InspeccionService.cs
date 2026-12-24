using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs.Inspeccion;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Mecano.Logica.Servicios
{
    public class InspeccionService : IInspeccionService
    {
        private readonly IDbContextFactory<MecanoDBContext> _factory;
        private readonly ILogger<InspeccionService> _logger;
        private readonly IAuditoriaService _auditoria;
        private readonly IReloj _reloj;

        public InspeccionService(
            IDbContextFactory<MecanoDBContext> factory,
            ILogger<InspeccionService> logger,
            IAuditoriaService auditoria,
            IReloj reloj)
        {
            _factory = factory;
            _logger = logger;
            _auditoria = auditoria;
            _reloj = reloj;
        }

        public async Task<InspeccionVehicularDTO?> ObtenerPorCitaAsync(int citaId, int? mecanicoId = null)
        {
            await using var context = await _factory.CreateDbContextAsync();

            var query = context.Cita
                .AsNoTracking()
                .Where(c => c.CitaId == citaId);

            if (mecanicoId.HasValue)
            {
                query = query.Where(c => c.CitaMecanicos.Any(cm => cm.MecanicoId == mecanicoId.Value));
            }

            var datos = await query
                .Select(c => new
                {
                    c.CitaId,
                    c.Estado,
                    c.VehiculoId,
                    VehiculoPlaca = c.Vehiculo != null ? c.Vehiculo.Placa : string.Empty,
                    VehiculoMarca = c.Vehiculo != null ? c.Vehiculo.Marca : string.Empty,
                    VehiculoModelo = c.Vehiculo != null ? c.Vehiculo.Modelo : string.Empty,
                    VehiculoAnio = c.Vehiculo != null ? c.Vehiculo.Anio : 0,
                    VehiculoKilometraje = c.Vehiculo != null ? c.Vehiculo.Kilometraje : null,
                    PrimerMecanico = c.CitaMecanicos
                        .Select(cm => cm.Mecanico.Nombre)
                        .FirstOrDefault(),
                    Inspeccion = c.Inspeccion == null
                        ? null
                        : new
                        {
                            c.Inspeccion.InspeccionVehicularId,
                            c.Inspeccion.TipoCarroceria,
                            c.Inspeccion.Kilometraje,
                            c.Inspeccion.NivelCombustiblePorcentaje,
                            c.Inspeccion.AsesorNombre,
                            c.Inspeccion.ObservacionesGenerales,
                            c.Inspeccion.FechaCreacion,
                            c.Inspeccion.FechaActualizacion,
                            Marcas = c.Inspeccion.Marcas
                                .OrderBy(m => m.Orden)
                                .Select(m => new
                                {
                                    m.CodigoMarca,
                                    m.Orden,
                                    m.Categoria,
                                    m.Vista,
                                    m.PosX,
                                    m.PosY,
                                    m.Tamano,
                                    m.Observacion,
                                    m.CreadoEn
                                })
                                .ToList(),
                            ItemsInterior = c.Inspeccion.ItemsInterior
                                .OrderBy(it => it.Orden)
                                .Select(it => new
                                {
                                    it.Clave,
                                    it.Etiqueta,
                                    it.Orden,
                                    it.Estado,
                                    it.Observacion
                                })
                                .ToList()
                        }
                })
                .FirstOrDefaultAsync();

            if (datos is null)
                return null;

            var vehiculoDesc = ConstruirDescripcionVehiculo(datos.VehiculoMarca, datos.VehiculoModelo, datos.VehiculoAnio);
            var editable = datos.Estado != EstadoCita.Cancelado && datos.Estado != EstadoCita.Finalizado;

            if (datos.Inspeccion is null)
            {
                return new InspeccionVehicularDTO
                {
                    InspeccionId = null,
                    CitaId = datos.CitaId,
                    OrdenServicio = $"CITA-{datos.CitaId:D4}",
                    VehiculoId = datos.VehiculoId,
                    VehiculoPlaca = string.IsNullOrWhiteSpace(datos.VehiculoPlaca) ? string.Empty : Formatos.Placa(datos.VehiculoPlaca),
                    VehiculoDescripcion = vehiculoDesc,
                    TipoCarroceria = CatalogoInspeccion.InferirCarroceriaDesdeTexto($"{datos.VehiculoMarca} {datos.VehiculoModelo}"),
                    Kilometraje = datos.VehiculoKilometraje,
                    NivelCombustiblePorcentaje = 50,
                    AsesorNombre = datos.PrimerMecanico ?? string.Empty,
                    ObservacionesGenerales = string.Empty,
                    TieneInspeccionGuardada = false,
                    CitaEditable = editable,
                    Marcas = new List<MarcaAveriaDTO>(),
                    ChecklistInterior = CrearChecklistBase()
                };
            }

            var marcasDto = datos.Inspeccion.Marcas
                .Select((m, idx) =>
                {
                    var cat = CatalogoInspeccion.ObtenerCategoria(m.Categoria);
                    return new MarcaAveriaDTO
                    {
                        Id = m.CodigoMarca,
                        Numero = idx + 1,
                        Categoria = cat.Id,
                        CategoriaEtiqueta = cat.Etiqueta,
                        Vista = string.IsNullOrWhiteSpace(m.Vista)
                            ? CatalogoInspeccion.DetectarVistaPorCoordenadas(m.PosX, m.PosY)
                            : m.Vista,
                        X = Math.Round(m.PosX, 2, MidpointRounding.AwayFromZero),
                        Y = Math.Round(m.PosY, 2, MidpointRounding.AwayFromZero),
                        Tamano = Math.Round(m.Tamano, 2, MidpointRounding.AwayFromZero),
                        Observacion = m.Observacion ?? string.Empty,
                        CreadoEn = m.CreadoEn
                    };
                })
                .ToList();

            var itemsGuardados = datos.Inspeccion.ItemsInterior
                .Select(it => new ItemInteriorInspeccionDTO
                {
                    Clave = it.Clave,
                    Etiqueta = string.IsNullOrWhiteSpace(it.Etiqueta)
                        ? CatalogoInspeccion.ObtenerEtiquetaInterior(it.Clave)
                        : it.Etiqueta,
                    Orden = it.Orden,
                    Estado = it.Estado,
                    Observacion = it.Observacion ?? string.Empty
                })
                .ToList();

            var checklist = CompletarChecklistConBase(itemsGuardados);

            return new InspeccionVehicularDTO
            {
                InspeccionId = datos.Inspeccion.InspeccionVehicularId,
                CitaId = datos.CitaId,
                OrdenServicio = $"CITA-{datos.CitaId:D4}",
                VehiculoId = datos.VehiculoId,
                VehiculoPlaca = string.IsNullOrWhiteSpace(datos.VehiculoPlaca) ? string.Empty : Formatos.Placa(datos.VehiculoPlaca),
                VehiculoDescripcion = vehiculoDesc,
                TipoCarroceria = CatalogoInspeccion.NormalizarModelo(datos.Inspeccion.TipoCarroceria),
                Kilometraje = datos.Inspeccion.Kilometraje,
                NivelCombustiblePorcentaje = Math.Clamp(datos.Inspeccion.NivelCombustiblePorcentaje, 0, 100),
                AsesorNombre = datos.Inspeccion.AsesorNombre ?? string.Empty,
                ObservacionesGenerales = datos.Inspeccion.ObservacionesGenerales ?? string.Empty,
                FechaCreacion = datos.Inspeccion.FechaCreacion,
                FechaActualizacion = datos.Inspeccion.FechaActualizacion,
                TieneInspeccionGuardada = true,
                CitaEditable = editable,
                Marcas = marcasDto,
                ChecklistInterior = checklist
            };
        }

        public async Task<InspeccionVehicularDTO> GuardarAsync(GuardarInspeccionDTO dto, int? mecanicoId = null)
        {
            ArgumentNullException.ThrowIfNull(dto);

            if (dto.CitaId <= 0)
                throw new InvalidOperationException("La cita indicada no es válida.");

            if (!CatalogoInspeccion.EsModeloValido(dto.TipoCarroceria))
                throw new InvalidOperationException("El tipo de carrocería seleccionado no es válido.");

            if (dto.Kilometraje is < 0)
                throw new InvalidOperationException("El kilometraje no puede ser negativo.");

            if (dto.NivelCombustiblePorcentaje is < 0 or > 100)
                throw new InvalidOperationException("El nivel de combustible debe estar entre 0% y 100%.");

            var marcasValidas = NormalizarYValidarMarcas(dto.Marcas, _reloj.Ahora);
            var itemsValidados = NormalizarChecklistInterior(dto.ChecklistInterior);

            await using var context = await _factory.CreateDbContextAsync();
            await using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                var cita = await context.Cita
                    .Include(c => c.Vehiculo)
                    .Include(c => c.CitaMecanicos)
                    .Include(c => c.Inspeccion)
                        .ThenInclude(i => i!.Marcas)
                    .Include(c => c.Inspeccion)
                        .ThenInclude(i => i!.ItemsInterior)
                    .FirstOrDefaultAsync(c => c.CitaId == dto.CitaId);

                if (cita is null)
                    throw new InvalidOperationException($"La cita con ID {dto.CitaId} no existe.");

                if (mecanicoId.HasValue && !cita.CitaMecanicos.Any(cm => cm.MecanicoId == mecanicoId.Value))
                {
                    throw new InvalidOperationException(
                        "Solo el mecánico asignado a la cita o un administrador puede guardar la inspección.");
                }

                if (!cita.EstaActiva())
                {
                    throw new InvalidOperationException(
                        "No se puede modificar la inspección de una cita cancelada o finalizada.");
                }

                var ahora = _reloj.Ahora;
                var modeloNormalizado = CatalogoInspeccion.NormalizarModelo(dto.TipoCarroceria);
                var asesor = string.IsNullOrWhiteSpace(dto.AsesorNombre) ? null : dto.AsesorNombre.Trim();
                var obsGenerales = string.IsNullOrWhiteSpace(dto.ObservacionesGenerales) ? null : dto.ObservacionesGenerales.Trim();

                var inspeccion = cita.Inspeccion;
                var esNueva = inspeccion is null;

                if (inspeccion is null)
                {
                    inspeccion = new InspeccionVehicular
                    {
                        TallerId = cita.TallerId,
                        CitaId = cita.CitaId,
                        FechaCreacion = ahora,
                        FechaActualizacion = ahora
                    };
                    context.InspeccionesVehiculares.Add(inspeccion);
                }
                else
                {
                    inspeccion.FechaActualizacion = ahora;
                }

                // Las marcas se validaron antes de cargar la cita; se sellan con su taller.
                foreach (var marca in marcasValidas)
                {
                    marca.TallerId = cita.TallerId;
                }

                inspeccion.TipoCarroceria = modeloNormalizado;
                inspeccion.Kilometraje = dto.Kilometraje;
                inspeccion.NivelCombustiblePorcentaje = dto.NivelCombustiblePorcentaje;
                inspeccion.AsesorNombre = asesor;
                inspeccion.ObservacionesGenerales = obsGenerales;

                // Reemplazar marcas de forma explícita para evitar huérfanos en EF Core.
                if (inspeccion.Marcas.Count > 0)
                {
                    context.InspeccionMarcas.RemoveRange(inspeccion.Marcas);
                    inspeccion.Marcas.Clear();
                }

                foreach (var m in marcasValidas)
                {
                    inspeccion.Marcas.Add(m);
                }

                // Upsert del checklist interior respetando el índice único (InspeccionVehicularId, Clave).
                var existentesPorClave = inspeccion.ItemsInterior
                    .ToDictionary(it => it.Clave, StringComparer.OrdinalIgnoreCase);

                var clavesNuevas = new HashSet<string>(
                    itemsValidados.Select(i => i.Clave),
                    StringComparer.OrdinalIgnoreCase);

                var obsoletos = inspeccion.ItemsInterior
                    .Where(it => !clavesNuevas.Contains(it.Clave))
                    .ToList();

                if (obsoletos.Count > 0)
                {
                    context.InspeccionInteriorItems.RemoveRange(obsoletos);
                    foreach (var ob in obsoletos)
                        inspeccion.ItemsInterior.Remove(ob);
                }

                for (var i = 0; i < itemsValidados.Count; i++)
                {
                    var itemDto = itemsValidados[i];
                    if (existentesPorClave.TryGetValue(itemDto.Clave, out var existente))
                    {
                        existente.Etiqueta = itemDto.Etiqueta;
                        existente.Orden = i + 1;
                        existente.Estado = itemDto.Estado;
                        existente.Observacion = itemDto.Observacion;
                    }
                    else
                    {
                        inspeccion.ItemsInterior.Add(new InspeccionInteriorItem
                        {
                            TallerId = cita.TallerId,
                            Clave = itemDto.Clave,
                            Etiqueta = itemDto.Etiqueta,
                            Orden = i + 1,
                            Estado = itemDto.Estado,
                            Observacion = itemDto.Observacion
                        });
                    }
                }

                // Sincronizar odómetro del vehículo cuando la inspección informa un valor válido.
                if (dto.Kilometraje.HasValue && cita.Vehiculo is not null)
                {
                    cita.Vehiculo.Kilometraje = dto.Kilometraje.Value;
                }

                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                var hallazgosInterior = itemsValidados.Count(it =>
                    it.Estado is EstadoItemInspeccion.Observacion or EstadoItemInspeccion.Malo);

                var detalleAuditoria =
                    $"Cita #{cita.CitaId}: inspección {(esNueva ? "creada" : "actualizada")} " +
                    $"({CatalogoInspeccion.ObtenerEtiquetaModelo(modeloNormalizado)}, " +
                    $"{marcasValidas.Count} avería(s), " +
                    $"combustible {dto.NivelCombustiblePorcentaje}%, " +
                    $"km {(dto.Kilometraje?.ToString() ?? "-")}, " +
                    $"hallazgos interior {hallazgosInterior}).";

                _logger.LogInformation("Inspección guardada para Cita {CitaId} ({Averias} averías).",
                    cita.CitaId, marcasValidas.Count);

                await _auditoria.RegistrarAsync(
                    "GUARDAR_INSPECCION_CITA",
                    "Cita",
                    cita.CitaId.ToString(),
                    detalleAuditoria,
                    usuarioId: mecanicoId?.ToString());
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            var actualizada = await ObtenerPorCitaAsync(dto.CitaId, mecanicoId);
            return actualizada!;
        }

        public async Task<List<InspeccionResumenVehiculoDTO>> ObtenerResumenPorVehiculoAsync(int vehiculoId)
        {
            await using var context = await _factory.CreateDbContextAsync();

            return await context.InspeccionesVehiculares
                .AsNoTracking()
                .Where(i => i.Cita.VehiculoId == vehiculoId)
                .OrderByDescending(i => i.Cita.Fecha)
                .ThenByDescending(i => i.Cita.HoraInicio)
                .Select(i => new InspeccionResumenVehiculoDTO
                {
                    CitaId = i.CitaId,
                    FechaCita = i.Cita.Fecha,
                    ServicioNombre = i.Cita.Servicio != null ? i.Cita.Servicio.Nombre : null,
                    EstadoCita = i.Cita.Estado,
                    TipoCarroceria = i.TipoCarroceria,
                    Kilometraje = i.Kilometraje,
                    NivelCombustiblePorcentaje = i.NivelCombustiblePorcentaje,
                    TotalAverias = i.Marcas.Count,
                    ItemsInteriorConHallazgo = i.ItemsInterior.Count(it =>
                        it.Estado == EstadoItemInspeccion.Observacion || it.Estado == EstadoItemInspeccion.Malo),
                    FechaActualizacion = i.FechaActualizacion,
                    AsesorNombre = i.AsesorNombre
                })
                .ToListAsync();
        }

        private static List<InspeccionMarca> NormalizarYValidarMarcas(
            IReadOnlyCollection<GuardarMarcaAveriaDTO>? marcas,
            DateTime ahora)
        {
            var resultado = new List<InspeccionMarca>();
            if (marcas is null || marcas.Count == 0)
                return resultado;

            var orden = 1;
            foreach (var raw in marcas)
            {
                if (!CatalogoInspeccion.EsCategoriaValida(raw.Categoria))
                    throw new InvalidOperationException($"Categoría de avería no válida: '{raw.Categoria}'.");

                if (raw.X is < 0m or > 100m || raw.Y is < 0m or > 100m)
                    throw new InvalidOperationException("Las coordenadas de una avería deben estar entre 0% y 100%.");

                var x = Math.Round(raw.X, 2, MidpointRounding.AwayFromZero);
                var y = Math.Round(raw.Y, 2, MidpointRounding.AwayFromZero);
                var tamano = Math.Round(raw.Tamano, 2, MidpointRounding.AwayFromZero);

                if (tamano < CatalogoInspeccion.TamanoMinimo || tamano > CatalogoInspeccion.TamanoMaximo)
                {
                    throw new InvalidOperationException(
                        $"El tamaño de la marca debe estar entre {CatalogoInspeccion.TamanoMinimo}% y {CatalogoInspeccion.TamanoMaximo}%.");
                }

                var categoria = CatalogoInspeccion.ObtenerCategoria(raw.Categoria);
                var codigo = string.IsNullOrWhiteSpace(raw.Id)
                    ? $"avg-{Guid.NewGuid().ToString("N")[..8]}"
                    : raw.Id.Trim();
                if (codigo.Length > 40)
                    codigo = codigo[..40];

                var obs = string.IsNullOrWhiteSpace(raw.Observacion) ? null : raw.Observacion.Trim();
                if (obs is { Length: > 500 })
                    obs = obs[..500];

                resultado.Add(new InspeccionMarca
                {
                    CodigoMarca = codigo,
                    Orden = orden++,
                    Categoria = categoria.Id,
                    Vista = CatalogoInspeccion.DetectarVistaPorCoordenadas(x, y),
                    PosX = x,
                    PosY = y,
                    Tamano = tamano,
                    Observacion = obs,
                    CreadoEn = raw.CreadoEn.HasValue && raw.CreadoEn.Value != default
                        ? raw.CreadoEn.Value
                        : ahora
                });
            }

            return resultado;
        }

        private static List<(string Clave, string Etiqueta, EstadoItemInspeccion Estado, string? Observacion)>
            NormalizarChecklistInterior(IReadOnlyCollection<GuardarItemInteriorDTO>? items)
        {
            var mapaEntrada = new Dictionary<string, GuardarItemInteriorDTO>(StringComparer.OrdinalIgnoreCase);
            if (items is not null)
            {
                foreach (var item in items)
                {
                    if (string.IsNullOrWhiteSpace(item.Clave))
                        continue;

                    var clave = item.Clave.Trim();
                    if (!CatalogoInspeccion.EsClaveInteriorValida(clave))
                        continue;

                    mapaEntrada[clave] = item;
                }
            }

            var lista = new List<(string, string, EstadoItemInspeccion, string?)>(CatalogoInspeccion.ItemsInteriorBase.Count);
            foreach (var baseItem in CatalogoInspeccion.ItemsInteriorBase)
            {
                if (mapaEntrada.TryGetValue(baseItem.Clave, out var recibido))
                {
                    var estado = Enum.IsDefined(typeof(EstadoItemInspeccion), recibido.Estado)
                        ? recibido.Estado
                        : EstadoItemInspeccion.Bueno;
                    var obs = string.IsNullOrWhiteSpace(recibido.Observacion) ? null : recibido.Observacion.Trim();
                    if (obs is { Length: > 300 })
                        obs = obs[..300];

                    lista.Add((baseItem.Clave, baseItem.Etiqueta, estado, obs));
                }
                else
                {
                    lista.Add((baseItem.Clave, baseItem.Etiqueta, EstadoItemInspeccion.Bueno, null));
                }
            }

            return lista;
        }

        private static List<ItemInteriorInspeccionDTO> CrearChecklistBase()
        {
            return CatalogoInspeccion.ItemsInteriorBase
                .Select((it, idx) => new ItemInteriorInspeccionDTO
                {
                    Clave = it.Clave,
                    Etiqueta = it.Etiqueta,
                    Orden = idx + 1,
                    Estado = EstadoItemInspeccion.Bueno,
                    Observacion = string.Empty
                })
                .ToList();
        }

        private static List<ItemInteriorInspeccionDTO> CompletarChecklistConBase(List<ItemInteriorInspeccionDTO> guardados)
        {
            var porClave = guardados.ToDictionary(x => x.Clave, StringComparer.OrdinalIgnoreCase);
            var resultado = new List<ItemInteriorInspeccionDTO>(CatalogoInspeccion.ItemsInteriorBase.Count);
            var orden = 1;

            foreach (var baseItem in CatalogoInspeccion.ItemsInteriorBase)
            {
                if (porClave.TryGetValue(baseItem.Clave, out var existente))
                {
                    existente.Orden = orden++;
                    resultado.Add(existente);
                }
                else
                {
                    resultado.Add(new ItemInteriorInspeccionDTO
                    {
                        Clave = baseItem.Clave,
                        Etiqueta = baseItem.Etiqueta,
                        Orden = orden++,
                        Estado = EstadoItemInspeccion.Bueno,
                        Observacion = string.Empty
                    });
                }
            }

            return resultado;
        }

        private static string ConstruirDescripcionVehiculo(string? marca, string? modelo, int anio)
        {
            var partes = new[] { marca?.Trim(), modelo?.Trim() }
                .Where(s => !string.IsNullOrWhiteSpace(s));
            var baseDesc = string.Join(" ", partes);
            if (anio > 0)
                return string.IsNullOrWhiteSpace(baseDesc) ? anio.ToString() : $"{baseDesc} {anio}";
            return string.IsNullOrWhiteSpace(baseDesc) ? "-" : baseDesc;
        }
    }
}
