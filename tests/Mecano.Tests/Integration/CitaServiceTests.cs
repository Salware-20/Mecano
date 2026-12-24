using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs;
using Mecano.Entidad.Excepciones;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Servicios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Mecano.Tests.Integration;

[Collection("Postgres")]
[Trait("Category", "Integration")]
public class CitaServiceTests : IAsyncLifetime
{
    private readonly PostgresFixture _fixture;

    public CitaServiceTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => LimpiarCitasAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [SkippableFact]
    public async Task AgendarCita_rechaza_el_domingo()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var domingo = ProximoDomingo();
        var dto = NuevaCita(domingo, new TimeOnly(10, 0), _fixture.MecanicoFrenosId, _fixture.ServicioFrenosId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CrearCitaService().AgendarCitaAsync(dto));

        Assert.Contains("domingos", ex.Message);
    }

    [SkippableFact]
    public async Task AgendarCita_rechaza_una_cita_que_termina_despues_de_las_seis()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var fecha = ProximoDiaLaboral(DateTime.Today.AddDays(7));
        var dto = NuevaCita(fecha, new TimeOnly(17, 30), _fixture.MecanicoFrenosId, _fixture.ServicioFrenosId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CrearCitaService().AgendarCitaAsync(dto));

        Assert.Contains("6:00", ex.Message);
    }

    [SkippableFact]
    public async Task AgendarCita_rechaza_un_mecanico_inactivo()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var fecha = ProximoDiaLaboral(DateTime.Today.AddDays(7));
        var dto = NuevaCita(fecha, new TimeOnly(10, 0), _fixture.MecanicoFrenosInactivoId, _fixture.ServicioFrenosId);

        await Assert.ThrowsAsync<InactiveMechanicException>(
            () => CrearCitaService().AgendarCitaAsync(dto));
    }

    [SkippableFact]
    public async Task AgendarCita_rechaza_un_servicio_inactivo()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var fecha = ProximoDiaLaboral(DateTime.Today.AddDays(7));
        var dto = NuevaCita(fecha, new TimeOnly(10, 0), _fixture.MecanicoFrenosId, _fixture.ServicioInactivoId);

        await Assert.ThrowsAsync<InactiveServiceException>(
            () => CrearCitaService().AgendarCitaAsync(dto));
    }

    [SkippableFact]
    public async Task AgendarCita_rechaza_mecanicos_de_distinta_especialidad()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var fecha = ProximoDiaLaboral(DateTime.Today.AddDays(7));
        var dto = NuevaCita(fecha, new TimeOnly(10, 0), _fixture.MecanicoFrenosId, _fixture.ServicioFrenosId);
        dto.MecanicosIds.Add(_fixture.MecanicoMotorId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CrearCitaService().AgendarCitaAsync(dto));

        Assert.Contains("misma especialidad", ex.Message);
    }

    [SkippableFact]
    public async Task AgendarCita_rechaza_el_solape_de_uno_de_los_mecanicos()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var fecha = ProximoDiaLaboral(DateTime.Today.AddDays(7));
        var servicio = CrearCitaService();

        await servicio.AgendarCitaAsync(
            NuevaCita(fecha, new TimeOnly(10, 0), _fixture.MecanicoFrenosId, _fixture.ServicioFrenosId));

        var solapada = NuevaCita(fecha, new TimeOnly(10, 30), _fixture.MecanicoFrenosId, _fixture.ServicioFrenosId);

        await Assert.ThrowsAsync<AppointmentOverlapException>(
            () => servicio.AgendarCitaAsync(solapada));
    }

    [SkippableFact]
    public async Task CancelarCita_con_menos_de_24_horas_registra_auditoria_tardia()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var inicio = DateTime.Now.AddHours(23);
        var citaId = await InsertarCitaAsync(
            inicio.Date,
            TimeOnly.FromDateTime(inicio),
            EstadoCita.Confirmado,
            _fixture.MecanicoFrenosId);

        await CrearCitaService().CancelarCitaAsync(citaId);

        await using var context = _fixture.CreateContext();
        var log = await context.AuditoriaLogs
            .Where(l => l.EntidadAfectada == "Cita" && l.EntidadId == citaId.ToString())
            .OrderByDescending(l => l.Id)
            .FirstAsync();

        Assert.Equal("CANCELAR_CITA_TARDIA", log.TipoAccion);
        Assert.Contains("CANCELACIÓN TARDÍA", log.Detalles);
    }

    [SkippableFact]
    public async Task CancelarCita_con_25_horas_registra_auditoria_no_tardia()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var inicio = DateTime.Now.AddHours(25);
        var citaId = await InsertarCitaAsync(
            inicio.Date,
            TimeOnly.FromDateTime(inicio),
            EstadoCita.Confirmado,
            _fixture.MecanicoFrenosId);

        await CrearCitaService().CancelarCitaAsync(citaId);

        await using var context = _fixture.CreateContext();
        var log = await context.AuditoriaLogs
            .Where(l => l.EntidadAfectada == "Cita" && l.EntidadId == citaId.ToString())
            .OrderByDescending(l => l.Id)
            .FirstAsync();

        Assert.Equal("CANCELAR_CITA", log.TipoAccion);
        Assert.DoesNotContain("CANCELACIÓN TARDÍA", log.Detalles);
    }

    [SkippableFact]
    public async Task TransicionarEstado_rechaza_pasar_de_pendiente_a_en_proceso()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var citaId = await InsertarCitaAsync(
            ProximoDiaLaboral(DateTime.Today.AddDays(7)),
            new TimeOnly(10, 0),
            EstadoCita.Pendiente,
            _fixture.MecanicoFrenosId);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CrearCitaService().TransicionarEstadoAsync(citaId, EstadoCita.EnProceso, null));
    }

    [SkippableFact]
    public async Task TransicionarEstado_rechaza_a_un_mecanico_no_asignado()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var citaId = await InsertarCitaAsync(
            ProximoDiaLaboral(DateTime.Today.AddDays(7)),
            new TimeOnly(10, 0),
            EstadoCita.Confirmado,
            _fixture.MecanicoFrenosId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CrearCitaService().TransicionarEstadoAsync(citaId, EstadoCita.EnProceso, _fixture.MecanicoMotorId));

        Assert.Contains("asignado", ex.Message);
    }

    [SkippableFact]
    public async Task TransicionarEstado_permite_iniciar_al_mecanico_asignado()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var citaId = await InsertarCitaAsync(
            ProximoDiaLaboral(DateTime.Today.AddDays(7)),
            new TimeOnly(10, 0),
            EstadoCita.Confirmado,
            _fixture.MecanicoFrenosId);

        var resultado = await CrearCitaService()
            .TransicionarEstadoAsync(citaId, EstadoCita.EnProceso, _fixture.MecanicoFrenosId);

        Assert.True(resultado);

        await using var context = _fixture.CreateContext();
        var cita = await context.Cita.FindAsync(citaId);
        Assert.NotNull(cita);
        Assert.Equal(EstadoCita.EnProceso, cita!.Estado);

        var log = await context.AuditoriaLogs
            .Where(l => l.EntidadAfectada == "Cita" && l.EntidadId == citaId.ToString())
            .OrderByDescending(l => l.Id)
            .FirstAsync();
        Assert.Equal("INICIAR_CITA", log.TipoAccion);
    }

    [SkippableFact]
    public async Task AgendarCita_congela_el_precio_y_el_catalogo_no_lo_reescribe()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var fecha = ProximoDiaLaboral(DateTime.Today.AddDays(7));
        var servicio = CrearCitaService();

        var cita = await servicio.AgendarCitaAsync(
            NuevaCita(fecha, new TimeOnly(10, 0), _fixture.MecanicoFrenosId, _fixture.ServicioFrenosId));

        Assert.Equal(25000m, cita.PrecioAcordado);

        try
        {
            // Sube el precio del catálogo: la cita ya agendada debe conservar el suyo.
            await using (var context = _fixture.CreateContext())
            {
                var catalogo = await context.Servicio.FindAsync(_fixture.ServicioFrenosId);
                Assert.NotNull(catalogo);
                catalogo!.Precio = 30000m;
                await context.SaveChangesAsync();
            }

            var detalle = await servicio.ObtenerDetallePorIdAsync(cita.CitaId);
            Assert.NotNull(detalle);
            Assert.Equal(25000m, detalle!.PrecioAcordado);
            Assert.Equal(30000m, detalle.ServicioPrecio);
        }
        finally
        {
            // Restaura el catálogo para no contaminar otras pruebas del fixture compartido.
            await using var context = _fixture.CreateContext();
            var catalogo = await context.Servicio.FindAsync(_fixture.ServicioFrenosId);
            if (catalogo is not null)
            {
                catalogo.Precio = 25000m;
                await context.SaveChangesAsync();
            }
        }
    }

    [SkippableFact]
    public async Task EditarCita_solo_cambia_el_precio_cuando_cambia_el_servicio()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var fecha = ProximoDiaLaboral(DateTime.Today.AddDays(7));
        var servicio = CrearCitaService();

        var cita = await servicio.AgendarCitaAsync(
            NuevaCita(fecha, new TimeOnly(10, 0), _fixture.MecanicoFrenosId, _fixture.ServicioFrenosId));

        var editadaMismoServicio = await servicio.ActualizarCitaAsync(new EditarCitaDTO
        {
            Id = cita.CitaId,
            VehiculoId = _fixture.VehiculoId,
            ServicioId = _fixture.ServicioFrenosId,
            NotasAdmin = "Cambio solo de notas"
        });

        Assert.True(editadaMismoServicio);

        await using (var context = _fixture.CreateContext())
        {
            var actual = await context.Cita.FindAsync(cita.CitaId);
            Assert.NotNull(actual);
            Assert.Equal(25000m, actual!.PrecioAcordado);
        }

        var editadaOtroServicio = await servicio.ActualizarCitaAsync(new EditarCitaDTO
        {
            Id = cita.CitaId,
            VehiculoId = _fixture.VehiculoId,
            ServicioId = _fixture.ServicioMotorId,
            NotasAdmin = null
        });

        Assert.True(editadaOtroServicio);

        await using (var context = _fixture.CreateContext())
        {
            var actual = await context.Cita.FindAsync(cita.CitaId);
            Assert.NotNull(actual);
            Assert.Equal(30000m, actual!.PrecioAcordado);
        }
    }

    [SkippableFact]
    public async Task ReprogramarCita_conserva_el_precio_acordado()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var fecha = ProximoDiaLaboral(DateTime.Today.AddDays(7));
        var servicio = CrearCitaService();

        var cita = await servicio.AgendarCitaAsync(
            NuevaCita(fecha, new TimeOnly(10, 0), _fixture.MecanicoFrenosId, _fixture.ServicioFrenosId));

        var nuevaFecha = ProximoDiaLaboral(fecha.AddDays(1));
        var reprogramada = await servicio.ReprogramarCitaAsync(new ReprogramarCitaDTO
        {
            Id = cita.CitaId,
            Fecha = nuevaFecha,
            HoraInicio = new TimeOnly(14, 0),
            MecanicosIds = new List<int> { _fixture.MecanicoFrenosId }
        });

        Assert.True(reprogramada);

        await using var context = _fixture.CreateContext();
        var actual = await context.Cita.FindAsync(cita.CitaId);
        Assert.NotNull(actual);
        Assert.Equal(25000m, actual!.PrecioAcordado);
    }

    private async Task LimpiarCitasAsync()
    {
        if (!_fixture.IsAvailable)
            return;

        await using var context = _fixture.CreateContext();

        // Las citas arrastran CitaMecanico y NotificacionLog por cascada; la
        // auditoría no tiene FK, por eso se limpia aparte.
        await context.AuditoriaLogs.ExecuteDeleteAsync();
        await context.Cita.ExecuteDeleteAsync();
    }

    private CitaService CrearCitaService()
    {
        var factory = new TestDbContextFactory(_fixture.ConnectionString!);
        var reloj = new RelojTaller(TimeProvider.System, TimeZoneInfo.Local);
        var auditoria = new AuditoriaService(
            factory,
            new FakeAuthenticationStateProvider(),
            NullLogger<AuditoriaService>.Instance,
            reloj);

        return new CitaService(
            factory,
            NullLogger<CitaService>.Instance,
            auditoria,
            reloj);
    }

    private AgendarCitaDTO NuevaCita(
        DateTime fecha,
        TimeOnly horaInicio,
        int mecanicoId,
        int servicioId) => new()
        {
            ClienteId = _fixture.ClienteId,
            VehiculoId = _fixture.VehiculoId,
            ServicioId = servicioId,
            SucursalId = _fixture.SucursalId,
            Fecha = fecha,
            HoraInicio = horaInicio,
            MecanicosIds = new List<int> { mecanicoId }
        };

    private async Task<int> InsertarCitaAsync(
        DateTime fecha,
        TimeOnly horaInicio,
        EstadoCita estado,
        int mecanicoId)
    {
        await using var context = _fixture.CreateContext();
        var cita = new Cita
        {
            TallerId = _fixture.TallerId,
            SucursalId = _fixture.SucursalId,
            ClienteId = _fixture.ClienteId,
            VehiculoId = _fixture.VehiculoId,
            ServicioId = _fixture.ServicioFrenosId,
            PrecioAcordado = 25000m,
            Fecha = fecha,
            HoraInicio = horaInicio,
            HoraFin = horaInicio.AddMinutes(60),
            Estado = estado,
            FechaCreacion = DateTime.Now,
            CitaMecanicos = new List<CitaMecanico>
            {
                new() { TallerId = _fixture.TallerId, MecanicoId = mecanicoId }
            }
        };

        context.Cita.Add(cita);
        await context.SaveChangesAsync();
        return cita.CitaId;
    }

    private static DateTime ProximoDomingo()
    {
        var fecha = DateTime.Today.AddDays(1);
        while (fecha.DayOfWeek != DayOfWeek.Sunday)
            fecha = fecha.AddDays(1);
        return fecha;
    }

    private static DateTime ProximoDiaLaboral(DateTime desde)
    {
        var fecha = desde.Date;
        while (fecha.DayOfWeek == DayOfWeek.Sunday)
            fecha = fecha.AddDays(1);
        return fecha;
    }
}
