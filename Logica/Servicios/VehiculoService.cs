using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;

namespace Mecano.Logica.Servicios;

public class VehiculoService : IVehiculoService
{
    private readonly IDbContextFactory<MecanoDBContext> _factory;
    private readonly ILogger<VehiculoService> _logger;
    private readonly IAuditoriaService _auditoria;
    private readonly IReloj _reloj;

    public VehiculoService(
        IDbContextFactory<MecanoDBContext> factory,
        ILogger<VehiculoService> logger,
        IAuditoriaService auditoria,
        IReloj reloj)
    {
        _factory   = factory;
        _logger    = logger;
        _auditoria = auditoria;
        _reloj     = reloj;
    }

    // ~~~ READ (por cliente) ~~~
    public async Task<List<Vehiculo>> ObtenerPorClienteAsync(int clienteId, bool incluirInactivos = false)
    {
        await using var context = await _factory.CreateDbContextAsync();

        // Por defecto solo activos; ClienteDetalle pasa incluirInactivos = true cuando el cliente está inactivo
        // para que el administrador pueda ver/transferir los vehículos que quedaron en cascada.
        var query = context.Vehiculo.Where(v => v.ClienteId == clienteId);
        if (!incluirInactivos)
            query = query.Where(v => v.Activo);

        return await query.AsNoTracking().ToListAsync();
    }

    // ~~~ READ (detalle por id) ~~~
    public async Task<VehiculoDetalleDTO?> ObtenerDetallePorIdAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await context.Vehiculo
            .AsNoTracking()
            .Where(v => v.VehiculoId == id)
            .Select(v => new VehiculoDetalleDTO
            {
                Id = v.VehiculoId,
                Placa = v.Placa,
                Marca = v.Marca,
                Modelo = v.Modelo,
                Anio = v.Anio,
                Kilometraje = v.Kilometraje,
                Color = v.Color,
                Notas = v.Notas,
                Activo = v.Activo,
                ClienteId = v.ClienteId,
                ClienteNombre = v.Cliente != null ? v.Cliente.NombreCompleto : null
            })
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Normaliza y valida los campos con invariante antes de persistir. Se ejecuta antes
    /// de la comprobación de unicidad: el índice único de Placa compara cadenas crudas,
    /// así que sin normalizar "abc-123" y "ABC123" entrarían como dos vehículos distintos.
    /// </summary>
    private static (string Placa, int Anio) NormalizarYValidar(string placaCruda, int anio)
    {
        var placa = Formatos.NormalizarPlaca(placaCruda);

        if (placa.Length != Formatos.LargoPlaca)
        {
            throw new InvalidOperationException(
                $"La placa debe tener exactamente {Formatos.LargoPlaca} caracteres alfanuméricos.");
        }

        if (anio is < 1900 or > 2100)
        {
            throw new InvalidOperationException("El año debe estar entre 1900 y 2100.");
        }

        return (placa, anio);
    }

    // ~~~ READ (conteo para el panel) ~~~
    public async Task<int> ContarActivosAsync()
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await context.Vehiculo.AsNoTracking().CountAsync(v => v.Activo);
    }

    // ~~~ CREATE ~~~
    public async Task<int> CrearAsync(NuevoVehiculoDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        // Normalizar y validar ANTES de tocar la base: el chequeo de duplicado y el
        // guardado deben operar sobre la misma forma del valor que realmente se persiste.
        var (placa, anio) = NormalizarYValidar(dto.Placa, dto.Anio);

        // El índice único de placa es por taller, así que la unicidad se valida dentro del
        // taller actual (el filtro global ya limita la consulta). Incluye desactivados.
        if (await context.Vehiculo.AnyAsync(v => v.Placa == placa))
        {
            _logger.LogWarning("Placa duplicada al crear vehículo: {Placa}", placa);
            throw new InvalidOperationException(
                $"Ya existe un vehículo con la placa {Formatos.Placa(placa)}");
        }

        var cliente = await context.Cliente
            .AsNoTracking()
            .Where(c => c.ClienteId == dto.ClienteId)
            .Select(c => new { c.TallerId })
            .FirstOrDefaultAsync();
        if (cliente is null)
            throw new InvalidOperationException("El cliente seleccionado no existe.");

        var nuevo = new Vehiculo
        {
            TallerId = cliente.TallerId,
            ClienteId = dto.ClienteId,
            Placa = placa,
            Marca = dto.Marca.Trim(),
            Modelo = dto.Modelo.Trim(),
            Anio = anio,
            Kilometraje = dto.Kilometraje,
            Color = string.IsNullOrWhiteSpace(dto.Color) ? null : dto.Color.Trim(),
            Notas = string.IsNullOrWhiteSpace(dto.Notas) ? null : dto.Notas.Trim(),
            Activo = true
        };

        context.Vehiculo.Add(nuevo);
        await context.SaveChangesAsync();
        return nuevo.VehiculoId;
    }

    // ~~~ UPDATE ~~~
    public async Task<bool> ActualizarAsync(ActualizarVehiculoDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var vehiculo = await context.Vehiculo
            .FirstOrDefaultAsync(v => v.VehiculoId == dto.Id);
        if (vehiculo is null) return false;

        var (placa, anio) = NormalizarYValidar(dto.Placa, dto.Anio);

        if (await context.Vehiculo.AnyAsync(v => v.Placa == placa && v.VehiculoId != dto.Id))
        {
            _logger.LogWarning("Placa duplicada al actualizar vehículo {Id}: {Placa}", dto.Id, placa);
            throw new InvalidOperationException(
                $"Ya existe otro vehículo con la placa {Formatos.Placa(placa)}");
        }

        vehiculo.Placa = placa;
        vehiculo.Marca = dto.Marca.Trim();
        vehiculo.Modelo = dto.Modelo.Trim();
        vehiculo.Anio = anio;
        vehiculo.Kilometraje = dto.Kilometraje;
        vehiculo.Color = string.IsNullOrWhiteSpace(dto.Color) ? null : dto.Color.Trim();
        vehiculo.Notas = string.IsNullOrWhiteSpace(dto.Notas) ? null : dto.Notas.Trim();

        await context.SaveChangesAsync();
        return true;
    }

    // ~~~ ELIMINAR (soft delete) ~~~
    public async Task<bool> EliminarAsync(int id)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var vehiculo = await context.Vehiculo
            .FirstOrDefaultAsync(v => v.VehiculoId == id);
        if (vehiculo is null) return false;

        // Soft delete: el vehículo tiene citas con FK Restrict y es historial del
        // cliente; un borrado duro destruiría el vínculo sin dejar rastro.
        vehiculo.Activo = false;
        await context.SaveChangesAsync();
        _logger.LogInformation("Vehículo {Id} desactivado.", id);
        await _auditoria.RegistrarAsync("DESACTIVAR_VEHICULO", "Vehiculo", id.ToString(), $"Vehículo #{id} ({vehiculo.Placa}) desactivado");
        return true;
    }

    // ~~~ TRANSFERIR ~~~
    public async Task<bool> TransferirAsync(int vehiculoId, int nuevoClienteId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var vehiculo = await context.Vehiculo
            .FirstOrDefaultAsync(v => v.VehiculoId == vehiculoId);
        if (vehiculo is null) return false;

        // Mismo propietario: no-op con mensaje claro (evita duplicar lógica cliente-side)
        if (vehiculo.ClienteId == nuevoClienteId)
        {
            throw new InvalidOperationException("El vehículo ya pertenece a este cliente.");
        }

        // Cliente destino debe existir y estar activo
        var destino = await context.Cliente
            .FirstOrDefaultAsync(c => c.ClienteId == nuevoClienteId);
        if (destino is null || !destino.Activo)
        {
            throw new InvalidOperationException("El cliente destino no está activo.");
        }

        // Bloquear si hay citas futuras (Fecha >= hoy y Estado no Cancelado/Finalizado)
        var hoy = _reloj.Hoy;
        var citasFuturas = await context.Cita.CountAsync(c =>
            c.VehiculoId == vehiculoId
            && c.Fecha >= hoy
            && c.Estado != EstadoCita.Cancelado
            && c.Estado != EstadoCita.Finalizado);

        if (citasFuturas > 0)
        {
            throw new InvalidOperationException(
                $"El vehículo tiene {citasFuturas} citas futuras. Cancelelas antes de transferirlo.");
        }

        // Ejecutar transferencia: cambia dueño y reactiva
        var clienteAnterior = vehiculo.ClienteId;
        vehiculo.ClienteId = nuevoClienteId;
        vehiculo.Activo = true;

        await context.SaveChangesAsync();
        _logger.LogInformation("Vehículo {Id} transferido del cliente {Origen} al cliente {Destino}.", vehiculoId, clienteAnterior, nuevoClienteId);
        await _auditoria.RegistrarAsync("REACTIVAR_VEHICULO", "Vehiculo", vehiculoId.ToString(), $"Vehículo #{vehiculoId} ({vehiculo.Placa}) transferido y reactivado para cliente #{nuevoClienteId}");
        return true;
    }
}
