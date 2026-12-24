using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs;
using Mecano.Entidad.DTOs.Mecanico;
using Mecano.Entidad.DTOs.Repuestos;
using Mecano.Entidad.Excepciones;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;

namespace Mecano.Logica.Servicios;

public class CitaService : ICitaService
{
    private readonly IDbContextFactory<MecanoDBContext> _factory;
    private readonly ILogger<CitaService> _logger;
    private readonly IAuditoriaService _auditoria;
    private readonly IReloj _reloj;

    public CitaService(
        IDbContextFactory<MecanoDBContext> factory,
        ILogger<CitaService> logger,
        IAuditoriaService auditoria,
        IReloj reloj)
    {
        _factory   = factory;
        _logger    = logger;
        _auditoria = auditoria;
        _reloj     = reloj;
    }

    public async Task<Cita> AgendarCitaAsync(AgendarCitaDTO dto)
    {
        using var context = await _factory.CreateDbContextAsync();

        var mecanicosIds = dto.MecanicosIds?.Distinct().ToList() ?? new List<int>();
        if (mecanicosIds.Count == 0)
        {
            throw new InvalidOperationException("Seleccione al menos un mecánico.");
        }

        var mecanicos = await context.Mecanico
            .Where(m => mecanicosIds.Contains(m.MecanicoId))
            .ToDictionaryAsync(m => m.MecanicoId);

        // Todos los mecánicos asignados deben existir y estar activos (defensa en
        // profundidad: la UI ya solo ofrece activos).
        foreach (var id in mecanicosIds)
        {
            if (!mecanicos.TryGetValue(id, out var mec) || !mec.Activo)
            {
                throw new InactiveMechanicException($"Mecánico con ID {id} no existe o está inactivo.");
            }
        }

        // El cliente y el vehículo deben existir en el taller y estar relacionados.
        var cliente = await context.Cliente.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ClienteId == dto.ClienteId);
        if (cliente is null)
        {
            throw new InvalidOperationException($"Cliente con ID {dto.ClienteId} no existe.");
        }

        var tallerId = cliente.TallerId;

        if (dto.VehiculoId is null)
        {
            throw new InvalidOperationException("Seleccione un vehículo para la cita.");
        }

        var vehiculo = await context.Vehiculo.AsNoTracking()
            .FirstOrDefaultAsync(v => v.VehiculoId == dto.VehiculoId.Value);
        if (vehiculo is null || vehiculo.ClienteId != cliente.ClienteId)
        {
            throw new InvalidOperationException("El vehículo seleccionado no pertenece al cliente de la cita.");
        }
        if (vehiculo.TallerId != tallerId)
        {
            throw new InvalidOperationException("El vehículo seleccionado no pertenece al taller del cliente.");
        }

        // Una cita solo admite mecánicos de una misma especialidad (defensa en profundidad:
        // la UI agrupa por especialidad, pero el servicio es la última barrera ante
        // llamadas directas o datos manipulados).
        if (mecanicos.Values.Select(m => m.EspecialidadId).Distinct().Count() > 1)
        {
            throw new InvalidOperationException("Todos los mecánicos de una cita deben pertenecer a la misma especialidad.");
        }

        if (mecanicos.Values.Any(m => m.TallerId != tallerId))
        {
            throw new InvalidOperationException("Los mecánicos seleccionados no pertenecen al taller del cliente.");
        }

        var servicio = await context.Servicio
            .FirstOrDefaultAsync(s => s.ServicioId == dto.ServicioId);
        if (servicio == null)
        {
            throw new InvalidOperationException($"Servicio con ID {dto.ServicioId} no existe.");
        }
        if (servicio.TallerId != tallerId)
        {
            throw new InvalidOperationException("El servicio seleccionado no pertenece al taller del cliente.");
        }

        // Un servicio desactivado no se puede agendar (defensa en profundidad: la UI
        // solo ofrece servicios activos, pero la desactivación puede ocurrir en paralelo).
        if (!servicio.Activo)
        {
            throw new InactiveServiceException("El servicio seleccionado está desactivado. Elige un servicio activo para agendar la cita.");
        }

        // Reglas de agenda (defensa en profundidad: la UI ya las restringe, pero el
        // servicio es la última barrera ante llamadas directas o datos manipulados).
        if (dto.Fecha.Date < _reloj.Hoy)
        {
            throw new InvalidOperationException("No se pueden agendar citas en fechas pasadas.");
        }

        if (HorarioAtencion.EsDiaNoLaboral(dto.Fecha))
        {
            throw new InvalidOperationException("El taller no atiende los domingos.");
        }

        var apertura = HorarioAtencion.Apertura;
        var cierre = HorarioAtencion.Cierre;

        if (dto.HoraInicio < apertura || dto.HoraInicio >= cierre)
        {
            throw new InvalidOperationException("El horario de atención es de 8:00 a. m. a 6:00 p. m.");
        }

        if (dto.Fecha.Date == _reloj.Hoy && dto.HoraInicio <= TimeOnly.FromDateTime(_reloj.Ahora))
        {
            throw new InvalidOperationException("No se pueden agendar citas en horarios que ya pasaron.");
        }

        var horaFin = dto.HoraInicio.AddMinutes(servicio.DuracionMinutos);

        if (horaFin > cierre)
        {
            throw new InvalidOperationException("La cita terminaría después del horario de atención (6:00 p. m.).");
        }

        // El vehículo ya fue validado arriba. Resolvemos la sucursal: si se indicó,
        // debe existir en el taller y estar activa; si no, se usa la principal activa
        // o, si el taller aún no tiene sucursales registradas, se crea la principal implícita.
        Sucursal? sucursal;
        if (dto.SucursalId is int sucursalId && sucursalId > 0)
        {
            sucursal = await context.Sucursales
                .FirstOrDefaultAsync(s => s.SucursalId == sucursalId && s.TallerId == tallerId);
            if (sucursal is null)
                throw new InvalidOperationException($"Sucursal con ID {sucursalId} no existe.");
            if (!sucursal.Activa)
                throw new InvalidOperationException("La sucursal seleccionada está cerrada. Elija una sucursal activa.");
        }
        else
        {
            var sucursales = await context.Sucursales
                .Where(s => s.TallerId == tallerId)
                .ToListAsync();

            if (sucursales.Count == 0)
            {
                sucursal = new Sucursal
                {
                    TallerId = tallerId,
                    Nombre = "Sucursal Principal",
                    EsPrincipal = true,
                    Activa = true,
                    FechaCreacion = _reloj.Ahora
                };
                context.Sucursales.Add(sucursal);
                await context.SaveChangesAsync();
            }
            else
            {
                sucursal = sucursales.FirstOrDefault(s => s.EsPrincipal && s.Activa)
                    ?? sucursales.FirstOrDefault(s => s.Activa);
                if (sucursal is null)
                    throw new InvalidOperationException("No hay sucursales activas para agendar citas.");
            }
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            int vehiculoId = dto.VehiculoId.Value;

            // La cita ocupa el tramo para TODOS los mecánicos asignados: si alguno
            // está ocupado, se rechaza la cita completa indicando cuál conflicto.
            foreach (var id in mecanicosIds)
            {
                bool overlapExists = await context.Cita
                    .AnyAsync(c => c.CitaMecanicos.Any(cm => cm.MecanicoId == id)
                                && c.Fecha.Date == dto.Fecha.Date
                                && c.Estado != EstadoCita.Cancelado
                                && c.Estado != EstadoCita.Finalizado
                                && c.HoraInicio < horaFin
                                && dto.HoraInicio < c.HoraFin);

                if (overlapExists)
                {
                    throw new AppointmentOverlapException(
                        $"El mecánico {mecanicos[id].Nombre} ya tiene una cita asignada en ese horario.");
                }
            }

            var cita = new Cita
            {
                TallerId = tallerId,
                SucursalId = sucursal.SucursalId,
                ClienteId = dto.ClienteId,
                VehiculoId = vehiculoId,
                ServicioId = dto.ServicioId,
                // Snapshot: el precio queda congelado al agendar. Los cambios
                // posteriores del catálogo no alteran citas existentes.
                PrecioAcordado = servicio.Precio,
                Fecha = dto.Fecha,
                HoraInicio = dto.HoraInicio,
                HoraFin = horaFin,
                Estado = EstadoCita.Pendiente,
                FechaCreacion = _reloj.Ahora,
                CitaMecanicos = mecanicosIds
                    .Select(id => new CitaMecanico { MecanicoId = id, TallerId = tallerId })
                    .ToList()
            };

            context.Cita.Add(cita);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            
            return await context.Cita
                .Include(c => c.Cliente)
                .Include(c => c.Vehiculo)
                .Include(c => c.Servicio)
                .Include(c => c.CitaMecanicos)
                .FirstAsync(c => c.CitaId == cita.CitaId);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error agendando la cita.");
            throw;
        }
    }

    public async Task CancelarCitaAsync(int citaId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var cita = await context.Cita
            .Include(c => c.Repuestos)
            .FirstOrDefaultAsync(c => c.CitaId == citaId);

        if (cita == null)
        {
            throw new InvalidOperationException($"La cita con ID {citaId} no existe.");
        }

        // Una cita terminada (finalizada o ya cancelada) no se deshace desde el listado.
        if (cita.Estado == EstadoCita.Finalizado || cita.Estado == EstadoCita.Cancelado)
        {
            throw new InvalidOperationException(
                $"La cita ya está {TextoEstado(cita.Estado)}: su estado no se puede modificar.");
        }

        var origen = cita.Estado;
        await using var transaction = await context.Database.BeginTransactionAsync();

        try
        {
            // Actualización condicional: si otra sesión cambió el estado entre la
            // lectura y la escritura, no se devuelve stock dos veces.
            var afectadas = await context.Cita
                .Where(c => c.CitaId == citaId && c.Estado == origen)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, EstadoCita.Cancelado));

            if (afectadas == 0)
            {
                throw new InvalidOperationException(
                    "La cita cambió de estado mientras se cancelaba. Actualice la página e intente de nuevo.");
            }

            // Los repuestos reservados vuelven al inventario: la cita no se ejecutó.
            await DevolverStockRepuestosAsync(context, cita);

            await transaction.CommitAsync();
            await RegistrarCancelacionAsync(cita, origen, mecanicoId: null);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<Cita>> ObtenerPorRangoAsync(DateTime inicio, DateTime fin)
    {
        using var context = await _factory.CreateDbContextAsync();
        return await context.Cita
            .Include(c => c.Cliente)
            .Include(c => c.Vehiculo)
            .Include(c => c.Servicio)
            .Include(c => c.Sucursal)
            .Include(c => c.CitaMecanicos)
                .ThenInclude(cm => cm.Mecanico)
            .Include(c => c.Repuestos)
                .ThenInclude(cr => cr.Repuesto)
            .Where(c => c.Fecha >= inicio.Date && c.Fecha <= fin.Date)
            .AsNoTracking()
            .ToListAsync();
    }

    // ~~~ READ (proyección compartida) ~~~
    // Misma proyección para el listado paginado y el panel de citas del cliente:
    // evita materializar el grafo y mantiene un único contrato de lectura.
    private static readonly Expression<Func<Cita, CitaDTO>> ProyeccionListado = c => new CitaDTO
    {
        Id = c.CitaId,
        Fecha = c.Fecha,
        HoraInicio = c.HoraInicio,
        HoraFin = c.HoraFin,
        Estado = c.Estado,
        SucursalId = c.SucursalId,
        SucursalNombre = c.Sucursal != null ? c.Sucursal.Nombre : null,
        ClienteId = c.ClienteId,
        ClienteNombre = c.Cliente != null ? c.Cliente.NombreCompleto : null,
        ClienteActivo = c.Cliente != null && c.Cliente.Activo,
        VehiculoId = c.VehiculoId,
        VehiculoPlaca = c.Vehiculo != null ? c.Vehiculo.Placa : null,
        ServicioId = c.ServicioId,
        ServicioNombre = c.Servicio != null ? c.Servicio.Nombre : null,
        ServicioActivo = c.Servicio != null && c.Servicio.Activo,
        Mecanicos = c.CitaMecanicos
            .Select(cm => new MecanicoDTO
            {
                Id                 = cm.MecanicoId,
                Nombre             = cm.Mecanico.Nombre,
                Email              = cm.Mecanico.Email,
                Cedula             = cm.Mecanico.Cedula,
                TipoIdentificacion = cm.Mecanico.TipoIdentificacion,
                Telefono           = cm.Mecanico.Telefono,
                EspecialidadId     = cm.Mecanico.EspecialidadId,
                EspecialidadNombre = cm.Mecanico.Especialidad != null ? cm.Mecanico.Especialidad.Nombre : null,
                Activo             = cm.Mecanico.Activo
            })
            .ToList()
    };

    // ~~~ READ (por cliente) ~~~
    public async Task<List<CitaDTO>> ObtenerPorClienteAsync(int clienteId)
    {
        using var context = await _factory.CreateDbContextAsync();

        // Proyección directa: no usamos Include para no materializar el grafo completo.
        return await context.Cita
            .AsNoTracking()
            .Where(c => c.ClienteId == clienteId)
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.HoraInicio)
            .Select(ProyeccionListado)
            .ToListAsync();
    }

    public async Task<List<CitaListaMecanicoDTO>> ObtenerPorClienteParaMecanicoAsync(int clienteId, int mecanicoId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        // El alcance es innegociable: solo citas del cliente donde el mecánico está
        // asignado. Proyección restringida (sin PII de colegas ni precios).
        return await context.Cita
            .AsNoTracking()
            .Where(c => c.ClienteId == clienteId
                && c.CitaMecanicos.Any(cm => cm.MecanicoId == mecanicoId))
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.HoraInicio)
            .Select(ProyeccionListaMecanico)
            .ToListAsync();
    }

    public async Task<List<CitaDTO>> ObtenerPorVehiculoAsync(int vehiculoId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await context.Cita
            .AsNoTracking()
            .Where(c => c.VehiculoId == vehiculoId)
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.HoraInicio)
            .Select(ProyeccionListado)
            .ToListAsync();
    }

    // ~~~ READ (listado paginado) ~~~
    public async Task<List<CitaDTO>> BuscarPaginadoAsync(FiltroCitasDTO filtro, int pagina, int tamanioPagina)
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await AplicarFiltro(context.Cita.AsNoTracking(), filtro)
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.HoraInicio)
            .Skip((pagina - 1) * tamanioPagina)
            .Take(tamanioPagina)
            .Select(ProyeccionListado)
            .ToListAsync();
    }

    public async Task<int> ContarAsync(FiltroCitasDTO filtro)
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await AplicarFiltro(context.Cita.AsNoTracking(), filtro).CountAsync();
    }

    // ~~~ READ (detalle) ~~~
    public async Task<CitaDetalleDTO?> ObtenerDetallePorIdAsync(int citaId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        return await context.Cita
            .AsNoTracking()
            .Where(c => c.CitaId == citaId)
            .Select(c => new CitaDetalleDTO
            {
                Id = c.CitaId,
                Fecha = c.Fecha,
                HoraInicio = c.HoraInicio,
                HoraFin = c.HoraFin,
                Estado = c.Estado,
                FechaCreacion = c.FechaCreacion,
                NotasAdmin = c.NotasAdmin,

                SucursalId = c.SucursalId,
                SucursalNombre = c.Sucursal != null ? c.Sucursal.Nombre : null,
                SucursalActiva = c.Sucursal != null && c.Sucursal.Activa,

                ClienteId = c.ClienteId,
                ClienteNombre = c.Cliente != null ? c.Cliente.NombreCompleto : null,
                ClienteActivo = c.Cliente != null && c.Cliente.Activo,
                ClienteCedula = c.Cliente != null ? c.Cliente.CedulaIdentidad : null,
                ClienteTipoIdentificacion = c.Cliente != null ? c.Cliente.TipoIdentificacion : default,
                ClienteTelefono = c.Cliente != null ? c.Cliente.Telefono : null,
                ClienteCorreo = c.Cliente != null ? c.Cliente.Correo : null,

                VehiculoId = c.VehiculoId,
                VehiculoPlaca = c.Vehiculo != null ? c.Vehiculo.Placa : null,
                VehiculoMarca = c.Vehiculo != null ? c.Vehiculo.Marca : null,
                VehiculoModelo = c.Vehiculo != null ? c.Vehiculo.Modelo : null,
                VehiculoAnio = c.Vehiculo != null ? c.Vehiculo.Anio : 0,

                ServicioId = c.ServicioId,
                ServicioNombre = c.Servicio != null ? c.Servicio.Nombre : null,
                ServicioDuracionMinutos = c.Servicio != null ? c.Servicio.DuracionMinutos : 0,
                // Precio actual del catálogo: lo usa el modal de edición para mostrar
                // las opciones de servicio. No es el precio congelado de la cita.
                ServicioPrecio = c.Servicio != null ? c.Servicio.Precio : 0m,
                PrecioAcordado = c.PrecioAcordado,
                ServicioActivo = c.Servicio != null && c.Servicio.Activo,

                Mecanicos = c.CitaMecanicos
                    .Select(cm => new MecanicoDTO
                    {
                        Id                 = cm.MecanicoId,
                        Nombre             = cm.Mecanico.Nombre,
                        Email              = cm.Mecanico.Email,
                        Cedula             = cm.Mecanico.Cedula,
                        TipoIdentificacion = cm.Mecanico.TipoIdentificacion,
                        Telefono           = cm.Mecanico.Telefono,
                        EspecialidadId     = cm.Mecanico.EspecialidadId,
                        EspecialidadNombre = cm.Mecanico.Especialidad != null ? cm.Mecanico.Especialidad.Nombre : null,
                        Activo             = cm.Mecanico.Activo
                    })
                    .ToList(),

                Repuestos = c.Repuestos
                    .OrderBy(cr => cr.Repuesto.Nombre)
                    .Select(cr => new CitaRepuestoDTO
                    {
                        Id = cr.CitaRepuestoId,
                        RepuestoId = cr.RepuestoId,
                        Nombre = cr.Repuesto.Nombre,
                        Codigo = cr.Repuesto.Codigo,
                        Cantidad = cr.Cantidad,
                        PrecioUnitario = cr.PrecioUnitario,
                        CostoUnitario = cr.CostoUnitario,
                        CobrarAlCliente = cr.CobrarAlCliente,
                        RepuestoActivo = cr.Repuesto.Activo,
                        StockActual = cr.Repuesto.Stock
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    // ~~~ UPDATE (datos no de agenda: vehículo, servicio y notas) ~~~
    // La fecha, la hora y el mecánico no se tocan aquí: eso es la reprogramación (fase posterior).
    public async Task<bool> ActualizarCitaAsync(EditarCitaDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var cita = await context.Cita
            .Include(c => c.CitaMecanicos)
            .FirstOrDefaultAsync(c => c.CitaId == dto.Id);
        if (cita is null)
            return false;

        if (!cita.EstaActiva())
            throw new InvalidOperationException("No se puede editar una cita cancelada o finalizada.");

        var servicio = await context.Servicio
            .FirstOrDefaultAsync(s => s.ServicioId == dto.ServicioId && s.TallerId == cita.TallerId);
        if (servicio is null)
            throw new InvalidOperationException($"Servicio con ID {dto.ServicioId} no existe.");

        // Se permite conservar el servicio/vehículo actual aunque esté inactivo, pero no
        // cambiar a uno inactivo (defensa en profundidad: la UI ya ofrece solo activos).
        if (!servicio.Activo && servicio.ServicioId != cita.ServicioId)
            throw new InvalidOperationException("El servicio seleccionado no está activo.");

        var vehiculo = await context.Vehiculo
            .FirstOrDefaultAsync(v => v.VehiculoId == dto.VehiculoId && v.TallerId == cita.TallerId);
        if (vehiculo is null || vehiculo.ClienteId != cita.ClienteId)
            throw new InvalidOperationException("El vehículo seleccionado no pertenece al cliente de la cita.");

        if (!vehiculo.Activo && vehiculo.VehiculoId != cita.VehiculoId)
            throw new InvalidOperationException("El vehículo seleccionado no está activo.");

        // Cambiar el servicio cambia la duración: se recalcula el fin y se revalida la agenda.
        // La cita ocupa el tramo para todos sus mecánicos: basta con que uno esté ocupado.
        var mecanicosIds = cita.CitaMecanicos.Select(cm => cm.MecanicoId).ToList();
        var fecha = cita.Fecha;
        var horaInicio = cita.HoraInicio;
        var horaFin = horaInicio.AddMinutes(servicio.DuracionMinutos);
        var cierre = HorarioAtencion.Cierre;
        if (horaFin > cierre)
            throw new InvalidOperationException("La cita terminaría después del horario de atención (6:00 p. m.).");

        bool overlapExists = await context.Cita.AnyAsync(c =>
            c.CitaId != dto.Id
            && c.CitaMecanicos.Any(cm => mecanicosIds.Contains(cm.MecanicoId))
            && c.Fecha.Date == fecha.Date
            && c.Estado != EstadoCita.Cancelado
            && c.Estado != EstadoCita.Finalizado
            && c.HoraInicio < horaFin
            && horaInicio < c.HoraFin);

        if (overlapExists)
            throw new AppointmentOverlapException("El mecánico ya tiene otra cita que se solapa con el nuevo horario.");

        var servicioAnteriorId = cita.ServicioId;
        var precioAnterior = cita.PrecioAcordado;

        cita.VehiculoId = dto.VehiculoId;
        cita.ServicioId = dto.ServicioId;
        cita.HoraFin = horaFin;
        cita.NotasAdmin = string.IsNullOrWhiteSpace(dto.NotasAdmin) ? null : dto.NotasAdmin.Trim();

        // El precio congelado solo cambia si la cita cambia de servicio. Editar
        // vehículo/notas o actualizar el catálogo no altera el precio acordado.
        if (dto.ServicioId != servicioAnteriorId)
            cita.PrecioAcordado = servicio.Precio;

        await context.SaveChangesAsync();
        _logger.LogInformation("Cita {Id} actualizada (vehículo {VehiculoId}, servicio {ServicioId}).",
            cita.CitaId, dto.VehiculoId, dto.ServicioId);

        await _auditoria.RegistrarAsync(
            "EDITAR_CITA",
            "Cita",
            cita.CitaId.ToString(),
            $"Cita #{cita.CitaId} editada: servicio {servicioAnteriorId} → {cita.ServicioId}; " +
            $"precio {Formatos.Moneda(precioAnterior)} → {Formatos.Moneda(cita.PrecioAcordado)}.");

        return true;
    }

    // ~~~ UPDATE (reprogramación: fecha, hora y mecánico) ~~~
    // El vehículo, el servicio y las notas no se tocan aquí: eso es la edición (fase anterior).
    public async Task<bool> ReprogramarCitaAsync(ReprogramarCitaDTO dto)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var cita = await context.Cita
            .Include(c => c.CitaMecanicos)
            .FirstOrDefaultAsync(c => c.CitaId == dto.Id);
        if (cita is null)
            return false;

        if (!cita.EstaActiva())
            throw new InvalidOperationException("No se puede reprogramar una cita cancelada o finalizada.");

        var mecanicosIds = dto.MecanicosIds?.Distinct().ToList() ?? new List<int>();
        if (mecanicosIds.Count == 0)
            throw new InvalidOperationException("Seleccione al menos un mecánico.");

        var mecanicos = await context.Mecanico
            .Where(m => mecanicosIds.Contains(m.MecanicoId))
            .ToDictionaryAsync(m => m.MecanicoId);

        foreach (var id in mecanicosIds)
        {
            if (!mecanicos.TryGetValue(id, out var mec) || !mec.Activo)
                throw new InactiveMechanicException($"Mecánico con ID {id} no existe o está inactivo.");
            if (mec.TallerId != cita.TallerId)
                throw new InvalidOperationException("Los mecánicos seleccionados no pertenecen al taller de la cita.");
        }

        // La reprogramación también debe respetar la especialidad compartida.
        if (mecanicos.Values.Select(m => m.EspecialidadId).Distinct().Count() > 1)
            throw new InvalidOperationException("Todos los mecánicos de una cita deben pertenecer a la misma especialidad.");

        var servicio = await context.Servicio
            .FirstOrDefaultAsync(s => s.ServicioId == cita.ServicioId);
        if (servicio is null)
            throw new InvalidOperationException($"Servicio con ID {cita.ServicioId} no existe.");

        if (dto.Fecha.Date < _reloj.Hoy)
            throw new InvalidOperationException("No se pueden reprogramar citas a fechas pasadas.");

        if (dto.Fecha.DayOfWeek == DayOfWeek.Sunday)
            throw new InvalidOperationException("El taller no atiende los domingos.");

        var apertura = new TimeOnly(8, 0);
        var cierre = new TimeOnly(18, 0);

        if (dto.HoraInicio < apertura || dto.HoraInicio >= cierre)
            throw new InvalidOperationException("El horario de atención es de 8:00 a. m. a 6:00 p. m.");

        if (dto.Fecha.Date == _reloj.Hoy && dto.HoraInicio <= TimeOnly.FromDateTime(_reloj.Ahora))
            throw new InvalidOperationException("No se pueden reprogramar citas a horarios que ya pasaron.");

        var horaFin = dto.HoraInicio.AddMinutes(servicio.DuracionMinutos);
        if (horaFin > cierre)
            throw new InvalidOperationException("La cita terminaría después del horario de atención (6:00 p. m.).");

        bool hayConflicto = false;
        string nomConflicto = string.Empty;
        foreach (var id in mecanicosIds)
        {
            bool overlapExists = await context.Cita.AnyAsync(c =>
                c.CitaId != dto.Id
                && c.CitaMecanicos.Any(cm => cm.MecanicoId == id)
                && c.Fecha.Date == dto.Fecha.Date
                && c.Estado != EstadoCita.Cancelado
                && c.Estado != EstadoCita.Finalizado
                && c.HoraInicio < horaFin
                && dto.HoraInicio < c.HoraFin);

            if (overlapExists)
            {
                hayConflicto = true;
                nomConflicto = mecanicos[id].Nombre;
                break;
            }
        }

        if (hayConflicto)
            throw new AppointmentOverlapException($"El mecánico {nomConflicto} ya tiene una cita asignada en ese horario.");

        // La reprogramación reemplaza el conjunto de mecánicos asignados y conserva
        // la sucursal original de la cita (no se reasigna).
        cita.CitaMecanicos.Clear();
        foreach (var id in mecanicosIds)
        {
            cita.CitaMecanicos.Add(new CitaMecanico { CitaId = cita.CitaId, MecanicoId = id, TallerId = cita.TallerId });
        }

        cita.Fecha = dto.Fecha;
        cita.HoraInicio = dto.HoraInicio;
        cita.HoraFin = horaFin;

        await context.SaveChangesAsync();
        _logger.LogInformation("Cita {Id} reprogramada a {Fecha} {Hora} con mecánicos {MecanicosIds}.",
            cita.CitaId, dto.Fecha, dto.HoraInicio, string.Join(", ", mecanicosIds));
        await _auditoria.RegistrarAsync("REPROGRAMAR_CITA", "Cita", cita.CitaId.ToString(), $"Cita #{cita.CitaId} reprogramada a {dto.Fecha:yyyy-MM-dd} {dto.HoraInicio} con mecánicos [{string.Join(", ", mecanicosIds)}]");
        return true;
    }

    // ~~~ UPDATE (transición de estado) ~~~
    // El mecánico solo puede iniciar (Confirmado → EnProceso) y finalizar
    // (EnProceso → Finalizado), y solo si está asignado; confirmar y cancelar son
    // exclusivos de administración (mecanicoId == null). Los estados terminales
    // (Finalizado y Cancelado) no se tocan.
    public async Task<bool> TransicionarEstadoAsync(int citaId, EstadoCita destino, int? mecanicoId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var cita = await context.Cita
            .Include(c => c.CitaMecanicos)
            .Include(c => c.Repuestos)
            .FirstOrDefaultAsync(c => c.CitaId == citaId);

        if (cita == null) return false;

        if (cita.Estado == EstadoCita.Finalizado || cita.Estado == EstadoCita.Cancelado)
        {
            throw new InvalidOperationException(
                $"La cita ya está {TextoEstado(cita.Estado)}: su estado no se puede modificar.");
        }

        var esAdmin = mecanicoId == null;

        if (!esAdmin)
        {
            if (destino != EstadoCita.EnProceso && destino != EstadoCita.Finalizado)
            {
                throw new InvalidOperationException(
                    "El mecánico solo puede iniciar o finalizar una cita; confirmar y cancelar son funciones de administración.");
            }

            if (!cita.CitaMecanicos.Any(cm => cm.MecanicoId == mecanicoId))
            {
                throw new InvalidOperationException(
                    "Solo el mecánico asignado a la cita puede cambiar su estado.");
            }
        }

        var valida = (cita.Estado, destino) switch
        {
            (EstadoCita.Pendiente, EstadoCita.Confirmado) => esAdmin,
            (EstadoCita.Pendiente, EstadoCita.Cancelado) => esAdmin,
            (EstadoCita.Confirmado, EstadoCita.EnProceso) => true,
            (EstadoCita.Confirmado, EstadoCita.Cancelado) => esAdmin,
            (EstadoCita.EnProceso, EstadoCita.Finalizado) => true,
            (EstadoCita.EnProceso, EstadoCita.Cancelado) => esAdmin,
            _ => false
        };

        if (!valida)
        {
            throw new InvalidOperationException(
                $"No se puede pasar una cita de {TextoEstado(cita.Estado)} a {TextoEstado(destino)}.");
        }

        var origen = cita.Estado;
        await using var transaction = await context.Database.BeginTransactionAsync();

        try
        {
            // Actualización condicional: evita que dos transiciones simultáneas
            // pisen el estado y, en cancelaciones, que el stock se devuelva dos veces.
            var afectadas = await context.Cita
                .Where(c => c.CitaId == citaId && c.Estado == origen)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, destino));

            if (afectadas == 0)
            {
                throw new InvalidOperationException(
                    "La cita cambió de estado mientras se actualizaba. Actualice la página e intente de nuevo.");
            }

            if (destino == EstadoCita.Cancelado)
                await DevolverStockRepuestosAsync(context, cita);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        _logger.LogInformation("Cita {Id}: {Origen} → {Destino} ({Quien}).",
            cita.CitaId, TextoEstado(origen), TextoEstado(destino),
            esAdmin ? "administración" : $"mecánico {mecanicoId}");

        if (destino == EstadoCita.EnProceso)
        {
            await _auditoria.RegistrarAsync("INICIAR_CITA", "Cita", cita.CitaId.ToString(), $"Cita #{cita.CitaId} iniciada ({TextoEstado(origen)} → En proceso)", mecanicoId?.ToString());
        }
        else if (destino == EstadoCita.Finalizado)
        {
            await _auditoria.RegistrarAsync("FINALIZAR_CITA", "Cita", cita.CitaId.ToString(), $"Cita #{cita.CitaId} finalizada ({TextoEstado(origen)} → Finalizada)", mecanicoId?.ToString());
        }
        else if (destino == EstadoCita.Cancelado)
        {
            await RegistrarCancelacionAsync(cita, origen, mecanicoId);
        }

        return true;
    }

    /// <summary>
    /// Devuelve al inventario todos los repuestos de la cita. Se ejecuta dentro de
    /// la misma transacción que cambia el estado: si la cancelación falla, el stock
    /// también se revierte.
    /// </summary>
    private static async Task DevolverStockRepuestosAsync(MecanoDBContext context, Cita cita)
    {
        foreach (var grupo in cita.Repuestos.GroupBy(cr => cr.RepuestoId))
        {
            var cantidad = grupo.Sum(cr => cr.Cantidad);

            await context.Repuesto
                .Where(r => r.RepuestoId == grupo.Key)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Stock, r => r.Stock + cantidad));
        }
    }

    // ~~~ CANCELACIÓN (Regla #5) ~~~
    // La marca de tardía se decide SIEMPRE en el servidor: la UI solo avisa.
    // La comparten las dos entradas de cancelación (TransicionarEstadoAsync y
    // CancelarCitaAsync) para que ninguna ruta omita el registro.
    private Task RegistrarCancelacionAsync(Cita cita, EstadoCita origen, int? mecanicoId)
    {        var inicio = ReglasCita.InicioProgramado(cita.Fecha, cita.HoraInicio);
        var ahora = _reloj.Ahora;
        var repuestos = cita.Repuestos.Sum(cr => cr.Cantidad);
        var detalles = $"Cita #{cita.CitaId} cancelada ({TextoEstado(origen)} → Cancelada)";
        if (repuestos > 0)
            detalles += $" · {repuestos} repuesto(s) devuelto(s) al stock";

        if (!ReglasCita.EsCancelacionTardia(inicio, ahora))
        {
            return _auditoria.RegistrarAsync("CANCELAR_CITA", "Cita", cita.CitaId.ToString(),
                detalles, mecanicoId?.ToString());
        }

        var horas = (inicio - ahora).TotalHours;
        var antelacion = horas < 0
            ? $"la cita ya había comenzado (inicio programado {inicio:dd/MM/yyyy HH:mm})"
            : $"faltaban {horas:0.#} h para el inicio programado ({inicio:dd/MM/yyyy HH:mm})";

        _logger.LogWarning("Cita {Id}: cancelación tardía ({Antelacion}).", cita.CitaId, antelacion);

        return _auditoria.RegistrarAsync("CANCELAR_CITA_TARDIA", "Cita", cita.CitaId.ToString(),
            $"{detalles} · CANCELACIÓN TARDÍA: {antelacion}.", mecanicoId?.ToString());
    }

    private static string TextoEstado(EstadoCita estado) => estado switch
    {
        EstadoCita.Pendiente => "Pendiente",
        EstadoCita.Confirmado => "Confirmada",
        EstadoCita.EnProceso => "En proceso",
        EstadoCita.Finalizado => "Finalizada",
        EstadoCita.Cancelado => "Cancelada",
        _ => estado.ToString()
    };

    // ~~~ VISTA DEL MECÁNICO (proyección restringida) ~~~
    // Igual que ProyeccionListado pero sin el PII de los colegas (solo nombre) y sin
    // precio: el listado del mecánico no es un listado de administración.
    private static readonly Expression<Func<Cita, CitaListaMecanicoDTO>> ProyeccionListaMecanico = c => new CitaListaMecanicoDTO
    {
        Id = c.CitaId,
        Fecha = c.Fecha,
        HoraInicio = c.HoraInicio,
        HoraFin = c.HoraFin,
        Estado = c.Estado,
        SucursalId = c.SucursalId,
        SucursalNombre = c.Sucursal != null ? c.Sucursal.Nombre : null,
        ClienteId = c.ClienteId,
        ClienteNombre = c.Cliente != null ? c.Cliente.NombreCompleto : null,
        ClienteActivo = c.Cliente != null && c.Cliente.Activo,
        VehiculoId = c.VehiculoId,
        VehiculoPlaca = c.Vehiculo != null ? c.Vehiculo.Placa : null,
        VehiculoMarca = c.Vehiculo != null ? c.Vehiculo.Marca : null,
        VehiculoModelo = c.Vehiculo != null ? c.Vehiculo.Modelo : null,
        VehiculoAnio = c.Vehiculo != null ? c.Vehiculo.Anio : 0,
        ServicioId = c.ServicioId,
        ServicioNombre = c.Servicio != null ? c.Servicio.Nombre : null,
        ServicioDuracionMinutos = c.Servicio != null ? c.Servicio.DuracionMinutos : 0,
        ServicioActivo = c.Servicio != null && c.Servicio.Activo,
        MecanicosNombres = c.CitaMecanicos
            .Select(cm => cm.Mecanico.Nombre)
            .ToList()
    };

    public async Task<List<CitaListaMecanicoDTO>> BuscarParaMecanicoAsync(
        int mecanicoId, FiltroCitasDTO filtro, int pagina, int tamanioPagina)
    {
        await using var context = await _factory.CreateDbContextAsync();

        // El alcance es innegociable: el filtro de mecánico siempre es el del claim,
        // pase lo que pase en el resto del DTO que mande la UI.
        filtro.MecanicoId = mecanicoId;

        return await AplicarFiltro(context.Cita.AsNoTracking(), filtro)
            // Agenda del mecánico: cronológico ascendente (lo próximo primero).
            .OrderBy(c => c.Fecha)
            .ThenBy(c => c.HoraInicio)
            .Skip((pagina - 1) * tamanioPagina)
            .Take(tamanioPagina)
            .Select(ProyeccionListaMecanico)
            .ToListAsync();
    }

    public async Task<int> ContarParaMecanicoAsync(int mecanicoId, FiltroCitasDTO filtro)
    {
        await using var context = await _factory.CreateDbContextAsync();

        filtro.MecanicoId = mecanicoId;
        return await AplicarFiltro(context.Cita.AsNoTracking(), filtro).CountAsync();
    }

    public async Task<CitaDetalleMecanicoDTO?> ObtenerDetalleParaMecanicoAsync(int citaId, int mecanicoId)
    {
        await using var context = await _factory.CreateDbContextAsync();

        // Sin precio ni NotasAdmin, y del cliente solo el nombre: datos de trabajo.
        // Además, solo citas asignadas al mecánico: teclear una URL no abre citas ajenas.
        return await context.Cita
            .AsNoTracking()
            .Where(c => c.CitaId == citaId
                && c.CitaMecanicos.Any(cm => cm.MecanicoId == mecanicoId))
            .Select(c => new CitaDetalleMecanicoDTO
            {
                Id = c.CitaId,
                Fecha = c.Fecha,
                HoraInicio = c.HoraInicio,
                HoraFin = c.HoraFin,
                Estado = c.Estado,
                FechaCreacion = c.FechaCreacion,
                SucursalId = c.SucursalId,
                SucursalNombre = c.Sucursal != null ? c.Sucursal.Nombre : null,
                ClienteId = c.ClienteId,
                ClienteNombre = c.Cliente != null ? c.Cliente.NombreCompleto : null,
                ClienteActivo = c.Cliente != null && c.Cliente.Activo,
                VehiculoId = c.VehiculoId,
                VehiculoPlaca = c.Vehiculo != null ? c.Vehiculo.Placa : null,
                VehiculoMarca = c.Vehiculo != null ? c.Vehiculo.Marca : null,
                VehiculoModelo = c.Vehiculo != null ? c.Vehiculo.Modelo : null,
                VehiculoAnio = c.Vehiculo != null ? c.Vehiculo.Anio : 0,
                VehiculoKilometraje = c.Vehiculo != null ? c.Vehiculo.Kilometraje : null,
                VehiculoNotas = c.Vehiculo != null ? c.Vehiculo.Notas : null,
                ServicioId = c.ServicioId,
                ServicioNombre = c.Servicio != null ? c.Servicio.Nombre : null,
                ServicioDuracionMinutos = c.Servicio != null ? c.Servicio.DuracionMinutos : 0,
                ServicioActivo = c.Servicio != null && c.Servicio.Activo,
                MecanicosNombres = c.CitaMecanicos
                    .Select(cm => cm.Mecanico.Nombre)
                    .ToList(),

                Repuestos = c.Repuestos
                    .OrderBy(cr => cr.Repuesto.Nombre)
                    .Select(cr => new CitaRepuestoMecanicoDTO
                    {
                        RepuestoId = cr.RepuestoId,
                        Nombre = cr.Repuesto.Nombre,
                        Codigo = cr.Repuesto.Codigo,
                        Cantidad = cr.Cantidad
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    // ~~~ FILTRO COMPARTIDO (listado + conteo) ~~~
    // BuscarPaginadoAsync y ContarAsync comparten este filtro para que el total de la
    // paginación coincida exactamente con el conjunto paginado.
    private static IQueryable<Cita> AplicarFiltro(IQueryable<Cita> query, FiltroCitasDTO filtro)
    {
        if (filtro.Desde is DateTime desde)
            query = query.Where(c => c.Fecha >= desde.Date);

        if (filtro.Hasta is DateTime hasta)
            query = query.Where(c => c.Fecha <= hasta.Date);

        if (filtro.MecanicoId is int mecanicoId)
            query = query.Where(c => c.CitaMecanicos.Any(cm => cm.MecanicoId == mecanicoId));

        if (filtro.SucursalId is int sucursalId)
            query = query.Where(c => c.SucursalId == sucursalId);

        if (filtro.Estado is EstadoCita estado)
            query = query.Where(c => c.Estado == estado);

        if (string.IsNullOrWhiteSpace(filtro.Termino))
            return query;

        var termino = filtro.Termino.Trim();
        // Misma doble comparación que ClienteService: la placa se guarda normalizada
        // (ABC123) pero se busca formateada (ABC-123), así que se prueba tal cual y normalizada.
        var placa = Formatos.NormalizarPlaca(termino);

        return query.Where(c =>
            EF.Functions.ILike(c.Cliente.NombreCompleto, $"%{termino}%")
            || (c.Vehiculo != null && EF.Functions.ILike(c.Vehiculo.Placa, $"%{termino}%"))
            || (c.Vehiculo != null && placa.Length > 0 && EF.Functions.ILike(c.Vehiculo.Placa, $"%{placa}%")));
    }
}
