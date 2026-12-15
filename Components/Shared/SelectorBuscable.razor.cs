using System.Linq.Expressions;
using Mecano.Entidad.Utilidades;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Mecano.Components.Shared;

/// <summary>
/// Selector con búsqueda en tiempo real para cualquier lista de elementos.
/// Es genérico en el tipo de elemento (<typeparamref name="TItem"/>) y en el
/// valor que se guarda (<typeparamref name="TValue"/>). El input siempre muestra
/// la etiqueta del elemento, nunca el valor crudo.
/// </summary>
public partial class SelectorBuscable<TItem, TValue> : ComponentBase, IAsyncDisposable
{
    private const int MaxResultadosPorDefecto = 50;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    /// <summary>Lista completa de opciones. Se filtra en memoria.</summary>
    [Parameter, EditorRequired]
    public IEnumerable<TItem> Items { get; set; } = Array.Empty<TItem>();

    /// <summary>Texto visible y nombre accesible de cada opción.</summary>
    [Parameter, EditorRequired]
    public Func<TItem, string> GetLabel { get; set; } = default!;

    /// <summary>Valor que se guarda en <see cref="Value"/> al elegir una opción.</summary>
    [Parameter, EditorRequired]
    public Func<TItem, TValue> GetValue { get; set; } = default!;

    /// <summary>
    /// Texto adicional para buscar (código, cédula, placa, etc.). Si se omite,
    /// se usa <see cref="GetLabel"/>.
    /// </summary>
    [Parameter]
    public Func<TItem, string?>? GetSearchText { get; set; }

    /// <summary>Segunda línea opcional que se muestra bajo la etiqueta.</summary>
    [Parameter]
    public Func<TItem, string?>? GetDescription { get; set; }

    /// <summary>Plantilla opcional para reemplazar la etiqueta y la descripción.</summary>
    [Parameter]
    public RenderFragment<TItem>? PlantillaItem { get; set; }

    /// <summary>Valor seleccionado. Se usa con <c>@bind-Value</c> o con <see cref="ValueChanged"/>.</summary>
    [Parameter]
    public TValue? Value { get; set; }

    /// <summary>Callback que se invoca al elegir o limpiar una opción.</summary>
    [Parameter]
    public EventCallback<TValue> ValueChanged { get; set; }

    /// <summary>
    /// Expresión del valor; <c>@bind-Value</c> la aporta automáticamente. Es
    /// opcional y sirve para integrarse con <see cref="EditContext"/> y mostrar
    /// las clases de validación del formulario.
    /// </summary>
    [Parameter]
    public Expression<Func<TValue>>? ValueExpression { get; set; }

    /// <summary>Id del input. Conviene indicarlo para asociar un <c>&lt;label for&gt;</c>.</summary>
    [Parameter]
    public string? Id { get; set; }

    /// <summary>Nombre accesible cuando no hay una etiqueta visible asociada.</summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    [Parameter]
    public string Placeholder { get; set; } = "Buscar…";

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Muestra el botón para limpiar la selección.</summary>
    [Parameter]
    public bool PermitirLimpiar { get; set; } = true;

    /// <summary>Tope de opciones renderizadas; el resto se afina escribiendo.</summary>
    [Parameter]
    public int MaxResultados { get; set; } = MaxResultadosPorDefecto;

    [Parameter]
    public string MensajeSinOpciones { get; set; } = "No hay opciones disponibles.";

    [Parameter]
    public string MensajeSinResultados { get; set; } = "Sin coincidencias.";

    [CascadingParameter]
    private EditContext? EditContext { get; set; }

    private readonly string _idGenerado = $"selector-{Guid.NewGuid():N}";
    private readonly List<Opcion> _opciones = new();
    private List<Opcion> _visibles = new();
    private IEnumerable<TItem>? _itemsRef;
    private int _itemsCount = -1;
    private Opcion? _seleccionada;
    private string _texto = string.Empty;
    private string _consulta = string.Empty;
    private string[] _terminos = Array.Empty<string>();
    private bool _abierto;
    private bool _editando;
    private int _indiceActivo = -1;
    private int _totalCoincidencias;
    private bool _desplazarActivo;
    private bool _disposed;
    private bool _jsRegistrado;
    private IJSObjectReference? _modulo;
    private DotNetObjectReference<SelectorBuscable<TItem, TValue>>? _referencia;
    private FieldIdentifier? _campo;
    private ElementReference _raiz;
    private ElementReference _entrada;

    private string IdCampo => string.IsNullOrWhiteSpace(Id) ? _idGenerado : Id;

    private string IdLista => $"{IdCampo}-lista";

    private string IdOpcion(int indice) => $"{IdLista}-opcion-{indice}";

    private string? IdActivo =>
        _abierto && _indiceActivo >= 0 && _indiceActivo < _visibles.Count
            ? IdOpcion(_indiceActivo)
            : null;

    private int LimiteResultados => Math.Max(1, MaxResultados);

    private bool TieneValor => !SonIguales(Value, default(TValue));

    private bool PuedeLimpiar =>
        PermitirLimpiar && !Disabled && (TieneValor || _seleccionada is not null);

    private string ClaseValidacion =>
        _campo is { } campo && EditContext is not null
            ? EditContext.FieldCssClass(campo)
            : string.Empty;

    private bool _campoInvalido =>
        _campo is { } campo &&
        EditContext is not null &&
        EditContext.GetValidationMessages(campo).Any();

    private string TextoResultados => _totalCoincidencias switch
    {
        0 => "Sin coincidencias",
        1 => "1 coincidencia",
        _ => $"{_totalCoincidencias} coincidencias"
    };

    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(GetLabel);
        ArgumentNullException.ThrowIfNull(GetValue);

        ActualizarCampoValidacion();

        var items = Items ?? Array.Empty<TItem>();
        var count = items is ICollection<TItem> coleccion ? coleccion.Count : -1;

        if (!ReferenceEquals(items, _itemsRef) || count != _itemsCount)
        {
            _itemsRef = items;
            _itemsCount = count;
            ReconstruirOpciones(items);
        }

        ActualizarSeleccion();

        if (!_abierto || !_editando)
            _texto = _seleccionada?.Etiqueta ?? string.Empty;

        if (Disabled && _abierto)
            CerrarMenu();

        if (_abierto)
            Filtrar();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
            return;

        if (!_jsRegistrado)
        {
            try
            {
                _modulo ??= await JS.InvokeAsync<IJSObjectReference>(
                    "import", "./js/selectorBuscable.js");

                _referencia ??= DotNetObjectReference.Create(this);

                await _modulo.InvokeVoidAsync("registrar", _raiz, _entrada, _referencia);
                _jsRegistrado = true;
            }
            catch (JSDisconnectedException) { }
            catch (TaskCanceledException) { }
            catch (ObjectDisposedException) { }
        }

        if (!_desplazarActivo || !_jsRegistrado || _modulo is null || _indiceActivo < 0)
            return;

        _desplazarActivo = false;

        try
        {
            await _modulo.InvokeVoidAsync("asegurarVisible", _raiz, _indiceActivo);
        }
        catch (JSDisconnectedException) { }
        catch (TaskCanceledException) { }
        catch (ObjectDisposedException) { }
    }

    /// <summary>
    /// Vuelve a leer las etiquetas y valores de <see cref="Items"/>. Útil si la
    /// lista se modifica en el mismo objeto en lugar de reemplazarse.
    /// </summary>
    public void Refrescar()
    {
        _itemsRef = null;
        _itemsCount = -1;
        ReconstruirOpciones(Items ?? Array.Empty<TItem>());
        ActualizarSeleccion();

        if (!_abierto || !_editando)
            _texto = _seleccionada?.Etiqueta ?? string.Empty;

        if (_abierto)
            Filtrar();

        StateHasChanged();
    }

    private void ActualizarCampoValidacion()
    {
        if (EditContext is null || ValueExpression is null)
        {
            _campo = null;
            return;
        }

        try
        {
            _campo = FieldIdentifier.Create(ValueExpression);
        }
        catch (ArgumentException)
        {
            // La expresión no representa un campo del modelo; no se integra
            // con la validación, pero el selector sigue funcionando.
            _campo = null;
        }
    }

    private void ReconstruirOpciones(IEnumerable<TItem> items)
    {
        _opciones.Clear();

        foreach (var item in items)
        {
            if (item is null)
                continue;

            var etiqueta = (GetLabel(item) ?? string.Empty).Trim();
            if (etiqueta.Length == 0)
                etiqueta = "(Sin nombre)";

            var textoParaBuscar = GetSearchText?.Invoke(item);
            if (string.IsNullOrWhiteSpace(textoParaBuscar))
                textoParaBuscar = etiqueta;

            _opciones.Add(new Opcion
            {
                Item = item,
                Valor = GetValue(item),
                Etiqueta = etiqueta,
                Descripcion = GetDescription?.Invoke(item),
                TextoParaBuscar = textoParaBuscar
            });
        }
    }

    private void ActualizarSeleccion()
    {
        _seleccionada = _opciones.FirstOrDefault(opcion => SonIguales(opcion.Valor, Value));
    }

    private void Filtrar()
    {
        _terminos = TextoBusqueda.ObtenerTerminos(_consulta);

        List<Opcion> coincidencias;
        if (_terminos.Length == 0)
        {
            coincidencias = _opciones;
        }
        else
        {
            coincidencias = _opciones
                .Where(opcion => TextoBusqueda.ContieneTodos(opcion.BusquedaNormalizada, _terminos))
                .ToList();
        }

        _totalCoincidencias = coincidencias.Count;

        IEnumerable<Opcion> ordenadas = coincidencias;
        if (_terminos.Length == 0 && _seleccionada is not null)
        {
            // La opción ya elegida aparece primero al abrir con el campo vacío;
            // así sigue visible aunque el resto de la lista se limite a MaxResultados.
            ordenadas = coincidencias.OrderByDescending(
                opcion => ReferenceEquals(opcion, _seleccionada));
        }

        _visibles = ordenadas.Take(LimiteResultados).ToList();

        if (_indiceActivo >= _visibles.Count)
            _indiceActivo = _visibles.Count - 1;
    }

    private bool EsSeleccionada(Opcion opcion) => SonIguales(opcion.Valor, Value);

    private void AbrirMenu()
    {
        _abierto = true;
        _editando = false;
        _consulta = string.Empty;
        _texto = _seleccionada?.Etiqueta ?? string.Empty;

        Filtrar();

        _indiceActivo = _seleccionada is not null && _visibles.Count > 0 ? 0 : -1;
        _desplazarActivo = _indiceActivo >= 0;
    }

    private void CerrarMenu()
    {
        _abierto = false;
        _editando = false;
        _consulta = string.Empty;
        _indiceActivo = -1;
        _desplazarActivo = false;
        _texto = _seleccionada?.Etiqueta ?? string.Empty;
    }

    private async Task AlEnfocar()
    {
        if (Disabled)
            return;

        // El menú se abre con clic, con las flechas o al escribir. Abrirlo solo
        // con el foco haría que el selector se desplegara al tabular por el
        // formulario o al devolver el foco después de limpiar la selección.
        if (_seleccionada is not null)
            await SeleccionarTextoAsync();
    }

    private void AlHacerClic()
    {
        if (Disabled || _abierto)
            return;

        AbrirMenu();
    }

    private void AlEscribir(ChangeEventArgs e)
    {
        if (Disabled)
            return;

        _texto = e.Value?.ToString() ?? string.Empty;
        _consulta = _texto;
        _editando = true;
        _abierto = true;

        Filtrar();

        _indiceActivo = _visibles.Count > 0 ? 0 : -1;
        _desplazarActivo = _indiceActivo >= 0;
    }

    private async Task AlPresionarTecla(KeyboardEventArgs e)
    {
        if (Disabled)
            return;

        switch (e.Key)
        {
            case "ArrowDown":
                if (!_abierto)
                {
                    AbrirMenu();
                    _indiceActivo = _visibles.Count > 0 ? 0 : -1;
                }
                else if (_visibles.Count > 0)
                {
                    _indiceActivo = _indiceActivo < 0
                        ? 0
                        : (_indiceActivo + 1) % _visibles.Count;
                }

                _desplazarActivo = _indiceActivo >= 0;
                break;

            case "ArrowUp":
                if (!_abierto)
                {
                    AbrirMenu();
                    _indiceActivo = _visibles.Count > 0 ? _visibles.Count - 1 : -1;
                }
                else if (_visibles.Count > 0)
                {
                    _indiceActivo = _indiceActivo <= 0
                        ? _visibles.Count - 1
                        : _indiceActivo - 1;
                }

                _desplazarActivo = _indiceActivo >= 0;
                break;

            case "Home" when _abierto:
                _indiceActivo = _visibles.Count > 0 ? 0 : -1;
                _desplazarActivo = _indiceActivo >= 0;
                break;

            case "End" when _abierto:
                _indiceActivo = _visibles.Count - 1;
                _desplazarActivo = _indiceActivo >= 0;
                break;

            case "Enter" when _abierto:
                if (_indiceActivo >= 0 && _indiceActivo < _visibles.Count)
                {
                    await SeleccionarAsync(_visibles[_indiceActivo]);
                }
                else if (_visibles.Count == 1)
                {
                    await SeleccionarAsync(_visibles[0]);
                }

                break;

            case "Escape" when _abierto:
                CerrarMenu();
                break;

            case "Tab" when _abierto:
                CerrarMenu();
                break;
        }
    }

    private async Task SeleccionarAsync(Opcion opcion)
    {
        _seleccionada = opcion;
        _texto = opcion.Etiqueta;
        _consulta = string.Empty;
        _editando = false;
        _abierto = false;
        _indiceActivo = -1;
        _desplazarActivo = false;

        if (!SonIguales(opcion.Valor, Value))
            await ValueChanged.InvokeAsync(opcion.Valor!);

        NotificarCampo();
        await EnfocarEntradaAsync();
    }

    private async Task LimpiarAsync()
    {
        if (Disabled)
            return;

        var teniaValor = TieneValor || _seleccionada is not null;

        _seleccionada = null;
        _texto = string.Empty;
        _consulta = string.Empty;
        _editando = false;
        _abierto = false;
        _indiceActivo = -1;
        _desplazarActivo = false;

        if (teniaValor)
            await ValueChanged.InvokeAsync(default!);

        NotificarCampo();
        await EnfocarEntradaAsync();
    }

    /// <summary>Invocado desde JS cuando el puntero cae fuera del componente.</summary>
    [JSInvokable]
    public void CerrarPorClicFuera()
    {
        if (!_abierto || _disposed)
            return;

        CerrarMenu();
        StateHasChanged();
    }

    private void NotificarCampo()
    {
        if (_campo is { } campo)
            EditContext?.NotifyFieldChanged(campo);
    }

    private async Task SeleccionarTextoAsync()
    {
        if (!_jsRegistrado || _modulo is null)
            return;

        try
        {
            await _modulo.InvokeVoidAsync("seleccionarTexto", _entrada);
        }
        catch (JSDisconnectedException) { }
        catch (TaskCanceledException) { }
        catch (ObjectDisposedException) { }
    }

    private async Task EnfocarEntradaAsync()
    {
        try
        {
            await _entrada.FocusAsync();
        }
        catch (JSDisconnectedException) { }
        catch (TaskCanceledException) { }
    }

    private static bool SonIguales(TValue? izquierda, TValue? derecha) =>
        EqualityComparer<TValue?>.Default.Equals(izquierda, derecha);

    private sealed class Opcion
    {
        private string? _busquedaNormalizada;

        public required TItem Item { get; init; }
        public TValue? Valor { get; init; }
        public required string Etiqueta { get; init; }
        public string? Descripcion { get; init; }
        public required string TextoParaBuscar { get; init; }

        public string BusquedaNormalizada =>
            _busquedaNormalizada ??= TextoBusqueda.Normalizar(TextoParaBuscar);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_jsRegistrado && _modulo is not null)
        {
            try
            {
                await _modulo.InvokeVoidAsync("destruir", _raiz);
            }
            catch (JSDisconnectedException) { }
            catch (TaskCanceledException) { }
            catch (ObjectDisposedException) { }
        }

        if (_modulo is not null)
        {
            try
            {
                await _modulo.DisposeAsync();
            }
            catch (JSDisconnectedException) { }
            catch (TaskCanceledException) { }
            catch (ObjectDisposedException) { }
        }

        _referencia?.Dispose();
    }
}
