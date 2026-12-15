using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs.Inspeccion;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Mecano.Components.Shared;

public partial class InspeccionVehicular : ComponentBase, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOpciones = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    [Parameter, EditorRequired]
    public int CitaId { get; set; }

    /// <summary>
    /// Identificador del mecánico autenticado; null si el usuario es Administrador.
    /// </summary>
    [Parameter]
    public int? MecanicoId { get; set; }

    /// <summary>
    /// Vehículo actual de la cita; fuerza recarga si la cita cambia de vehículo al editarse.
    /// </summary>
    [Parameter]
    public int VehiculoId { get; set; }

    /// <summary>
    /// Indica si la cita permite edición (falso cuando está Finalizada o Cancelada).
    /// </summary>
    [Parameter]
    public bool CitaEditable { get; set; } = true;

    [Parameter]
    public EventCallback OnGuardadoExitoso { get; set; }

    [Inject] private IInspeccionService InspeccionService { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;
    [Inject] private IReloj Reloj { get; set; } = null!;

    private ElementReference diagramaRef;
    private IJSObjectReference? moduloJs;
    private IJSObjectReference? instanciaJs;
    private DotNetObjectReference<InspeccionVehicular>? dotNetRef;
    private bool _disposed;
    private bool _inicializandoJs;
    private bool _necesitaSyncJs;

    private int _citaIdCargada;
    private int? _mecanicoIdCargado;
    private int _vehiculoIdCargado;
    private bool _ultimaCitaEditable = true;
    private bool cargando = true;
    private bool guardando;
    private bool sinAcceso;
    private string? mensajeError;
    private string? mensajeExito;

    // Estado de la hoja
    private InspeccionVehicularDTO? inspeccion;
    private string ordenServicio = string.Empty;
    private string placas = string.Empty;
    private string vehiculoDescripcion = string.Empty;
    private string tipoVehiculo = CatalogoInspeccion.ModeloPorDefecto;
    private string kilometrajeTexto = string.Empty;
    private int combustible = 50;
    private string asesorNombre = string.Empty;
    private string observacionesGenerales = string.Empty;
    private List<MarcaAveriaDTO> marcas = new();
    private List<ItemInteriorInspeccionDTO> checklistInterior = new();

    // Estado de UI
    private string categoriaActiva = CatalogoInspeccion.CategoriasAveria[0].Id;
    private string? marcaSeleccionadaId;
    private bool soloLecturaManual;
    private bool confirmarLimpiarTodo;
    private bool mostrarPanelJson;
    private string vistaJson = "completo"; // "completo" | "marcas"
    private bool estadoCopiado;
    private bool colapsada;

    private bool SoloLecturaEfectivo => !CitaEditable || !(inspeccion?.CitaEditable ?? true) || soloLecturaManual;

    private bool TieneHallazgosInterior =>
        checklistInterior.Any(i => i.Estado is EstadoItemInspeccion.Observacion or EstadoItemInspeccion.Malo);

    private int ConteoHallazgosInterior =>
        checklistInterior.Count(i => i.Estado is EstadoItemInspeccion.Observacion or EstadoItemInspeccion.Malo);

    protected override async Task OnParametersSetAsync()
    {
        if (_citaIdCargada != CitaId || _mecanicoIdCargado != MecanicoId || _vehiculoIdCargado != VehiculoId)
        {
            await CargarInspeccionAsync();
        }
        else if (inspeccion is not null && _ultimaCitaEditable != CitaEditable && instanciaJs is not null)
        {
            _necesitaSyncJs = true;
        }

        _ultimaCitaEditable = CitaEditable;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || cargando || inspeccion is null)
            return;

        if (instanciaJs is null && !_inicializandoJs)
        {
            _inicializandoJs = true;
            try
            {
                moduloJs ??= await JS.InvokeAsync<IJSObjectReference>(
                    "import", "./js/inspeccion/inspeccionInterop.js");

                dotNetRef ??= DotNetObjectReference.Create(this);

                if (_disposed)
                    return;

                instanciaJs = await moduloJs.InvokeAsync<IJSObjectReference>(
                    "crearInspector",
                    diagramaRef,
                    dotNetRef,
                    ConstruirPayloadJs());

                _necesitaSyncJs = false;
            }
            catch (JSDisconnectedException) { }
            catch (TaskCanceledException) { }
            catch (ObjectDisposedException) { }
            finally
            {
                _inicializandoJs = false;
            }
        }
        else if (_necesitaSyncJs && instanciaJs is not null)
        {
            _necesitaSyncJs = false;
            await SincronizarEstadoJsAsync();
        }
    }

    private async Task CargarInspeccionAsync()
    {
        cargando = true;
        sinAcceso = false;
        mensajeError = null;
        mensajeExito = null;
        confirmarLimpiarTodo = false;
        marcaSeleccionadaId = null;

        try
        {
            var cargada = await InspeccionService.ObtenerPorCitaAsync(CitaId, MecanicoId);
            _citaIdCargada = CitaId;
            _mecanicoIdCargado = MecanicoId;
            _vehiculoIdCargado = VehiculoId;

            if (cargada is null)
            {
                inspeccion = null;
                sinAcceso = true;
                return;
            }

            AplicarDtoAlEstado(cargada);
            soloLecturaManual = false;
            _necesitaSyncJs = true;
        }
        catch (Exception ex)
        {
            inspeccion = null;
            mensajeError = $"No se pudo cargar la hoja de inspección: {ex.Message}";
        }
        finally
        {
            cargando = false;
        }
    }

    private void AplicarDtoAlEstado(InspeccionVehicularDTO dto)
    {
        inspeccion = dto;
        ordenServicio = dto.OrdenServicio;
        placas = dto.VehiculoPlaca;
        vehiculoDescripcion = dto.VehiculoDescripcion;
        tipoVehiculo = CatalogoInspeccion.NormalizarModelo(dto.TipoCarroceria);
        kilometrajeTexto = dto.Kilometraje?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        combustible = Math.Clamp(dto.NivelCombustiblePorcentaje, 0, 100);
        asesorNombre = dto.AsesorNombre;
        observacionesGenerales = dto.ObservacionesGenerales;

        marcas = dto.Marcas
            .Select((m, idx) => new MarcaAveriaDTO
            {
                Id = m.Id,
                Numero = idx + 1,
                Categoria = m.Categoria,
                CategoriaEtiqueta = m.CategoriaEtiqueta,
                Vista = m.Vista,
                X = m.X,
                Y = m.Y,
                Tamano = m.Tamano,
                Observacion = m.Observacion,
                CreadoEn = m.CreadoEn
            })
            .ToList();

        checklistInterior = dto.ChecklistInterior
            .Select(it => new ItemInteriorInspeccionDTO
            {
                Clave = it.Clave,
                Etiqueta = it.Etiqueta,
                Orden = it.Orden,
                Estado = it.Estado,
                Observacion = it.Observacion
            })
            .ToList();
    }

    private object ConstruirPayloadJs() => new
    {
        modeloId = tipoVehiculo,
        categoriaActiva,
        soloLectura = SoloLecturaEfectivo,
        marcaSeleccionadaId,
        marcas = marcas.Select(m => new
        {
            id = m.Id,
            numero = m.Numero,
            categoria = m.Categoria,
            categoriaEtiqueta = m.CategoriaEtiqueta,
            vista = m.Vista,
            x = m.X,
            y = m.Y,
            tamano = m.Tamano,
            observacion = m.Observacion,
            creadoEn = m.CreadoEn
        }).ToArray()
    };

    private async Task SincronizarEstadoJsAsync()
    {
        if (_disposed || instanciaJs is null)
            return;

        try
        {
            await instanciaJs.InvokeVoidAsync("actualizarEstado", ConstruirPayloadJs());
        }
        catch (JSDisconnectedException) { }
        catch (TaskCanceledException) { }
        catch (ObjectDisposedException) { }
    }

    [JSInvokable]
    public void OnMarcaAgregada(MarcaAveriaJsInput nueva)
    {
        if (SoloLecturaEfectivo || nueva is null)
            return;

        if (string.IsNullOrWhiteSpace(nueva.Id) || marcas.Any(m => m.Id == nueva.Id))
            return;

        var cat = CatalogoInspeccion.ObtenerCategoria(nueva.Categoria);
        var x = Math.Clamp(Math.Round(nueva.X, 2, MidpointRounding.AwayFromZero), 0m, 100m);
        var y = Math.Clamp(Math.Round(nueva.Y, 2, MidpointRounding.AwayFromZero), 0m, 100m);
        var tam = Math.Clamp(
            Math.Round(nueva.Tamano, 2, MidpointRounding.AwayFromZero),
            CatalogoInspeccion.TamanoMinimo,
            CatalogoInspeccion.TamanoMaximo);

        marcas.Add(new MarcaAveriaDTO
        {
            Id = nueva.Id,
            Numero = marcas.Count + 1,
            Categoria = cat.Id,
            CategoriaEtiqueta = cat.Etiqueta,
            Vista = CatalogoInspeccion.DetectarVistaPorCoordenadas(x, y),
            X = x,
            Y = y,
            Tamano = tam,
            Observacion = nueva.Observacion ?? string.Empty,
            CreadoEn = DateTime.TryParse(nueva.CreadoEn, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fecha)
                ? fecha
                : Reloj.Ahora
        });

        marcaSeleccionadaId = nueva.Id;
        confirmarLimpiarTodo = false;
        mensajeExito = null;
        StateHasChanged();
    }

    [JSInvokable]
    public async Task OnMarcaSeleccionada(string marcaId, bool hacerScroll)
    {
        marcaSeleccionadaId = marcaId;
        StateHasChanged();

        if (hacerScroll && instanciaJs is not null && !_disposed)
        {
            try
            {
                await instanciaJs.InvokeVoidAsync("scrollListaItem", $"inspeccion-marca-{marcaId}");
            }
            catch (JSDisconnectedException) { }
            catch (TaskCanceledException) { }
            catch (ObjectDisposedException) { }
        }
    }

    [JSInvokable]
    public void OnMarcaEliminada(string marcaId)
    {
        if (SoloLecturaEfectivo)
            return;

        marcas.RemoveAll(m => m.Id == marcaId);
        RenumerarMarcas();

        if (marcaSeleccionadaId == marcaId)
            marcaSeleccionadaId = null;

        mensajeExito = null;
        _necesitaSyncJs = true;
        StateHasChanged();
    }

    private void RenumerarMarcas()
    {
        for (var i = 0; i < marcas.Count; i++)
            marcas[i].Numero = i + 1;
    }

    private async Task SeleccionarCarroceriaAsync(string modeloId)
    {
        if (SoloLecturaEfectivo || tipoVehiculo == modeloId)
            return;

        tipoVehiculo = CatalogoInspeccion.NormalizarModelo(modeloId);
        mensajeExito = null;
        await SincronizarEstadoJsAsync();
    }

    private async Task SeleccionarCategoriaAsync(string catId)
    {
        if (SoloLecturaEfectivo || categoriaActiva == catId)
            return;

        categoriaActiva = catId;
        await SincronizarEstadoJsAsync();
    }

    private async Task SeleccionarMarcaDesdeListaAsync(string marcaId)
    {
        marcaSeleccionadaId = marcaId;
        await SincronizarEstadoJsAsync();
    }

    private async Task EliminarMarcaDesdeListaAsync(string marcaId)
    {
        if (SoloLecturaEfectivo)
            return;

        marcas.RemoveAll(m => m.Id == marcaId);
        RenumerarMarcas();

        if (marcaSeleccionadaId == marcaId)
            marcaSeleccionadaId = null;

        mensajeExito = null;
        await SincronizarEstadoJsAsync();
    }

    private async Task LimpiarTodasLasMarcasAsync()
    {
        if (SoloLecturaEfectivo)
            return;

        marcas.Clear();
        marcaSeleccionadaId = null;
        confirmarLimpiarTodo = false;
        mensajeExito = null;
        await SincronizarEstadoJsAsync();
    }

    private async Task AlternarSoloLecturaAsync()
    {
        if (!CitaEditable || !(inspeccion?.CitaEditable ?? true))
            return;

        soloLecturaManual = !soloLecturaManual;
        confirmarLimpiarTodo = false;
        await SincronizarEstadoJsAsync();
    }

    private void OnKilometrajeInput(ChangeEventArgs e)
    {
        var raw = e.Value?.ToString() ?? string.Empty;
        kilometrajeTexto = new string(raw.Where(char.IsAsciiDigit).ToArray());
    }

    private void SeleccionarCombustible(int porcentaje)
    {
        if (SoloLecturaEfectivo)
            return;

        combustible = Math.Clamp(porcentaje, 0, 100);
        mensajeExito = null;
    }

    private void OnCombustibleSliderChange(ChangeEventArgs e)
    {
        if (SoloLecturaEfectivo)
            return;

        if (int.TryParse(e.Value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var val))
        {
            combustible = Math.Clamp(val, 0, 100);
            mensajeExito = null;
        }
    }

    private void CambiarEstadoInterior(ItemInteriorInspeccionDTO item, EstadoItemInspeccion nuevoEstado)
    {
        if (SoloLecturaEfectivo)
            return;

        item.Estado = nuevoEstado;
        mensajeExito = null;
    }

    private async Task GuardarInspeccionAsync()
    {
        if (guardando || SoloLecturaEfectivo || inspeccion is null)
            return;

        mensajeError = null;
        mensajeExito = null;

        int? kmParsed = null;
        if (!string.IsNullOrWhiteSpace(kilometrajeTexto))
        {
            if (!int.TryParse(kilometrajeTexto, NumberStyles.Integer, CultureInfo.InvariantCulture, out var km) || km < 0)
            {
                mensajeError = "El kilometraje debe ser un número entero mayor o igual a cero.";
                return;
            }
            kmParsed = km;
        }

        guardando = true;
        try
        {
            var payload = new GuardarInspeccionDTO
            {
                CitaId = CitaId,
                TipoCarroceria = tipoVehiculo,
                Kilometraje = kmParsed,
                NivelCombustiblePorcentaje = combustible,
                AsesorNombre = asesorNombre,
                ObservacionesGenerales = observacionesGenerales,
                Marcas = marcas.Select(m => new GuardarMarcaAveriaDTO
                {
                    Id = m.Id,
                    Categoria = m.Categoria,
                    X = m.X,
                    Y = m.Y,
                    Tamano = m.Tamano,
                    Observacion = m.Observacion,
                    CreadoEn = m.CreadoEn
                }).ToList(),
                ChecklistInterior = checklistInterior.Select(it => new GuardarItemInteriorDTO
                {
                    Clave = it.Clave,
                    Etiqueta = it.Etiqueta,
                    Estado = it.Estado,
                    Observacion = it.Observacion
                }).ToList()
            };

            var guardada = await InspeccionService.GuardarAsync(payload, MecanicoId);
            AplicarDtoAlEstado(guardada);
            await SincronizarEstadoJsAsync();

            mensajeExito = $"Inspección guardada correctamente ({marcas.Count} avería{(marcas.Count == 1 ? "" : "s")}).";

            if (OnGuardadoExitoso.HasDelegate)
                await OnGuardadoExitoso.InvokeAsync();
        }
        catch (Exception ex)
        {
            mensajeError = ex.Message;
        }
        finally
        {
            guardando = false;
        }
    }

    private string ObtenerJsonPreviewTexto()
    {
        if (vistaJson == "marcas")
            return JsonSerializer.Serialize(marcas, JsonOpciones);

        int? km = int.TryParse(kilometrajeTexto, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

        var resumen = new
        {
            sistema = "Mecano",
            citaId = CitaId,
            ordenServicio,
            tipoVehiculo,
            tipoVehiculoEtiqueta = CatalogoInspeccion.ObtenerEtiquetaModelo(tipoVehiculo),
            kilometraje = km,
            nivelCombustible = new
            {
                porcentaje = combustible,
                etiqueta = CatalogoInspeccion.FormatearEtiquetaCombustible(combustible)
            },
            vehiculo = new
            {
                ordenServicio,
                placas,
                vehiculo = vehiculoDescripcion,
                asesor = asesorNombre
            },
            observacionesGenerales,
            checklistInterior,
            totalAverias = marcas.Count,
            marcas
        };

        return JsonSerializer.Serialize(resumen, JsonOpciones);
    }

    private async Task CopiarJsonAsync()
    {
        if (_disposed || moduloJs is null)
            return;

        try
        {
            var ok = await moduloJs.InvokeAsync<bool>("copiarTexto", ObtenerJsonPreviewTexto());
            if (ok)
            {
                estadoCopiado = true;
                StateHasChanged();
                await Task.Delay(2000);
                if (!_disposed)
                {
                    estadoCopiado = false;
                    StateHasChanged();
                }
            }
        }
        catch (JSDisconnectedException) { }
        catch (TaskCanceledException) { }
        catch (ObjectDisposedException) { }
    }

    private static string FmtInv(double valor) =>
        valor.ToString("0.##", CultureInfo.InvariantCulture);

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (instanciaJs is not null)
        {
            try
            {
                await instanciaJs.InvokeVoidAsync("dispose");
            }
            catch (JSDisconnectedException) { }
            catch (TaskCanceledException) { }
            catch (ObjectDisposedException) { }

            try
            {
                await instanciaJs.DisposeAsync();
            }
            catch (JSDisconnectedException) { }
            catch (TaskCanceledException) { }
            catch (ObjectDisposedException) { }

            instanciaJs = null;
        }

        if (moduloJs is not null)
        {
            try
            {
                await moduloJs.DisposeAsync();
            }
            catch (JSDisconnectedException) { }
            catch (TaskCanceledException) { }
            catch (ObjectDisposedException) { }

            moduloJs = null;
        }

        dotNetRef?.Dispose();
        dotNetRef = null;
    }

    public sealed class MarcaAveriaJsInput
    {
        public string Id { get; set; } = string.Empty;
        public string Categoria { get; set; } = "golpe";
        public decimal X { get; set; }
        public decimal Y { get; set; }
        public decimal Tamano { get; set; }
        public string? Observacion { get; set; }
        public string? CreadoEn { get; set; }
    }
}
