using Mecano.Entidad.DTOs.Sucursal;
using Mecano.Logica.Interfaces;
using Microsoft.AspNetCore.Components;

namespace Mecano.Components.Pages.Sucursales;

public partial class Sucursales : ComponentBase
{
    private List<SucursalDTO> sucursales = new();
    private bool cargando = true;
    private bool guardando;

    private bool mostrarModal;
    private bool esEdicion;
    private int? idEditando;
    private CrearSucursalDTO modelo = new();
    private string? mensajeError;
    private string? mensajeExito;
    private string? mensajeErrorPagina;

    private SucursalDTO? sucursalACerrar;

    protected override async Task OnInitializedAsync() => await Cargar();

    private async Task Cargar()
    {
        cargando = true;
        try
        {
            sucursales = await SucursalService.ListarAsync(true);
        }
        catch (Exception ex)
        {
            mensajeErrorPagina = ex.Message;
        }
        finally
        {
            cargando = false;
        }
    }

    private void AbrirCrear()
    {
        esEdicion = false;
        idEditando = null;
        modelo = new CrearSucursalDTO();
        mensajeError = null;
        mensajeExito = null;
        mostrarModal = true;
    }

    private void AbrirEditar(SucursalDTO sucursal)
    {
        esEdicion = true;
        idEditando = sucursal.SucursalId;
        modelo = new CrearSucursalDTO
        {
            Nombre = sucursal.Nombre,
            Direccion = sucursal.Direccion,
            Telefono = sucursal.Telefono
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
                await SucursalService.ActualizarAsync(new ActualizarSucursalDTO
                {
                    SucursalId = idEditando.Value,
                    Nombre = modelo.Nombre,
                    Direccion = modelo.Direccion,
                    Telefono = modelo.Telefono
                });
                mensajeExito = "Sucursal actualizada correctamente.";
            }
            else
            {
                await SucursalService.CrearAsync(modelo);
                mensajeExito = "Sucursal creada correctamente.";
            }

            mostrarModal = false;
            await Cargar();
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

    private void ConfirmarCerrar(SucursalDTO sucursal) => sucursalACerrar = sucursal;

    private void CancelarCerrar() => sucursalACerrar = null;

    private async Task CerrarConfirmado()
    {
        if (sucursalACerrar is null) return;
        guardando = true;
        mensajeErrorPagina = null;
        try
        {
            await SucursalService.DesactivarAsync(sucursalACerrar.SucursalId);
            mensajeExito = "Sucursal cerrada correctamente.";
            sucursalACerrar = null;
            await Cargar();
        }
        catch (Exception ex)
        {
            mensajeErrorPagina = ex.Message;
            sucursalACerrar = null;
        }
        finally
        {
            guardando = false;
        }
    }

    private async Task Reactivar(SucursalDTO sucursal)
    {
        guardando = true;
        mensajeErrorPagina = null;
        try
        {
            await SucursalService.ReactivarAsync(sucursal.SucursalId);
            mensajeExito = "Sucursal reactivada correctamente.";
            await Cargar();
        }
        catch (Exception ex)
        {
            mensajeErrorPagina = ex.Message;
        }
        finally
        {
            guardando = false;
        }
    }
}
