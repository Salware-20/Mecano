using Mecano.Entidad.Constantes;
using Mecano.Entidad.DTOs.Repuestos;
using Microsoft.AspNetCore.Components;

namespace Mecano.Components.Pages.Repuestos
{
    public partial class Repuestos : ComponentBase
    {
        private List<RepuestoDTO> repuestos = new();
        private bool cargando = true;
        private bool guardando;

        private FiltroActivo filtro = FiltroActivo.Activos;
        private bool soloBajoStock;
        private string terminoBusqueda = string.Empty;

        // Modal crear/editar
        private bool mostrarModal;
        private bool esEdicion;
        private int? idEditando;
        private string? mensajeError;
        private string? mensajeExito;
        private CrearRepuestoDTO modelo = new();

        // Ajuste manual de existencias
        private RepuestoDTO? repuestoAjuste;
        private AjusteStockDTO ajuste = new();

        // Confirmación de activar/desactivar
        private RepuestoDTO? repuestoEstado;

        private bool HayModalAbierto => mostrarModal || repuestoAjuste is not null || repuestoEstado is not null;

        protected override async Task OnInitializedAsync() => await CargarRepuestos();

        private async Task CargarRepuestos()
        {
            cargando = true;
            try
            {
                repuestos = await RepuestoService.ObtenerTodosAsync(filtro);
            }
            catch (Exception ex)
            {
                mensajeError = ex.Message;
            }
            finally
            {
                cargando = false;
            }
        }

        // ~~~ Búsqueda y filtros locales ~~~

        private List<RepuestoDTO> Visibles
        {
            get
            {
                IEnumerable<RepuestoDTO> consulta = repuestos;

                if (soloBajoStock)
                    consulta = consulta.Where(r => r.BajoStock);

                var termino = terminoBusqueda.Trim();
                if (termino.Length > 0)
                {
                    consulta = consulta.Where(r =>
                        r.Nombre.Contains(termino, StringComparison.OrdinalIgnoreCase) ||
                        (r.Codigo?.Contains(termino, StringComparison.OrdinalIgnoreCase) ?? false));
                }

                return consulta.OrderBy(r => r.Nombre).ToList();
            }
        }

        private void OnBuscarCambio(ChangeEventArgs e) =>
            terminoBusqueda = e.Value?.ToString() ?? string.Empty;

        private void LimpiarBusqueda() => terminoBusqueda = string.Empty;

        private async Task CambiarFiltro(ChangeEventArgs e)
        {
            if (int.TryParse(e.Value?.ToString(), out var valor) &&
                Enum.IsDefined(typeof(FiltroActivo), valor))
            {
                filtro = (FiltroActivo)valor;
                await CargarRepuestos();
            }
        }

        private void CambiarSoloBajoStock(ChangeEventArgs e) =>
            soloBajoStock = e.Value is bool marcado && marcado;

        private string TextoVacio()
        {
            if (terminoBusqueda.Trim().Length > 0 || soloBajoStock)
                return "No se encontraron repuestos que coincidan con el filtro.";

            return filtro switch
            {
                FiltroActivo.Inactivos => "No hay repuestos inactivos.",
                FiltroActivo.Todos => "Aún no hay repuestos registrados.",
                _ => "Aún no hay repuestos activos. Crea el primero para controlar el inventario."
            };
        }

        // ~~~ Crear / editar ~~~

        private void AbrirCrear()
        {
            esEdicion = false;
            idEditando = null;
            modelo = new CrearRepuestoDTO();
            mensajeError = null;
            mensajeExito = null;
            mostrarModal = true;
        }

        private void AbrirEditar(RepuestoDTO repuesto)
        {
            esEdicion = true;
            idEditando = repuesto.Id;
            modelo = new CrearRepuestoDTO
            {
                Nombre = repuesto.Nombre,
                Codigo = repuesto.Codigo,
                Descripcion = repuesto.Descripcion,
                Costo = repuesto.Costo,
                PrecioVenta = repuesto.PrecioVenta,
                StockMinimo = repuesto.StockMinimo
            };
            mensajeError = null;
            mensajeExito = null;
            mostrarModal = true;
        }

        private void CerrarModal()
        {
            mostrarModal = false;
            mensajeError = null;
            idEditando = null;
        }

        private async Task Guardar()
        {
            guardando = true;
            mensajeError = null;
            try
            {
                if (esEdicion && idEditando.HasValue)
                {
                    await RepuestoService.ActualizarAsync(new ActualizarRepuestoDTO
                    {
                        Id = idEditando.Value,
                        Nombre = modelo.Nombre,
                        Codigo = modelo.Codigo,
                        Descripcion = modelo.Descripcion,
                        Costo = modelo.Costo,
                        PrecioVenta = modelo.PrecioVenta,
                        StockMinimo = modelo.StockMinimo
                    });
                    mensajeExito = $"Repuesto «{modelo.Nombre}» actualizado.";
                }
                else
                {
                    await RepuestoService.CrearAsync(modelo);
                    mensajeExito = $"Repuesto «{modelo.Nombre}» creado.";
                }

                CerrarModal();
                await CargarRepuestos();
            }
            catch (InvalidOperationException ex)
            {
                mensajeError = ex.Message;
            }
            finally
            {
                guardando = false;
            }
        }

        // ~~~ Ajuste de stock ~~~

        private void AbrirAjuste(RepuestoDTO repuesto)
        {
            repuestoAjuste = repuesto;
            ajuste = new AjusteStockDTO { RepuestoId = repuesto.Id };
            mensajeError = null;
            mensajeExito = null;
        }

        private void CerrarAjuste()
        {
            repuestoAjuste = null;
            mensajeError = null;
        }

        private async Task GuardarAjuste()
        {
            if (repuestoAjuste is null)
                return;

            guardando = true;
            mensajeError = null;
            try
            {
                var nombre = repuestoAjuste.Nombre;
                var stockNuevo = await RepuestoService.AjustarStockAsync(ajuste);
                mensajeExito = $"Stock de «{nombre}» actualizado a {stockNuevo}.";
                repuestoAjuste = null;
                await CargarRepuestos();
            }
            catch (InvalidOperationException ex)
            {
                mensajeError = ex.Message;
            }
            finally
            {
                guardando = false;
            }
        }

        // ~~~ Activar / desactivar ~~~

        private void ConfirmarCambioEstado(RepuestoDTO repuesto)
        {
            repuestoEstado = repuesto;
            mensajeError = null;
            mensajeExito = null;
        }

        private void CancelarCambioEstado()
        {
            repuestoEstado = null;
            mensajeError = null;
        }

        private async Task CambiarEstadoConfirmado()
        {
            if (repuestoEstado is null)
                return;

            guardando = true;
            mensajeError = null;
            try
            {
                var nombre = repuestoEstado.Nombre;
                var activar = !repuestoEstado.Activo;

                if (activar)
                    await RepuestoService.ReactivarAsync(repuestoEstado.Id);
                else
                    await RepuestoService.DesactivarAsync(repuestoEstado.Id);

                repuestoEstado = null;
                mensajeExito = activar
                    ? $"Repuesto «{nombre}» reactivado."
                    : $"Repuesto «{nombre}» desactivado.";
                await CargarRepuestos();
            }
            catch (InvalidOperationException ex)
            {
                mensajeError = ex.Message;
            }
            finally
            {
                guardando = false;
            }
        }
    }
}
