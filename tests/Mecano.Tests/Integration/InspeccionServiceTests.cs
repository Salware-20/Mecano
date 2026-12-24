using Mecano.Entidad.Clases;
using Mecano.Entidad.DTOs.Inspeccion;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Servicios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Mecano.Tests.Integration;

[Collection("Postgres")]
[Trait("Category", "Integration")]
public class InspeccionServiceTests : IAsyncLifetime
{
    private readonly PostgresFixture _fixture;

    public InspeccionServiceTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => LimpiarAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [SkippableFact]
    public async Task GuardarAsync_crea_inspeccion_y_sincroniza_kilometraje_del_vehiculo()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var citaId = await InsertarCitaAsync(EstadoCita.EnProceso, _fixture.MecanicoFrenosId);
        var servicio = CrearServicio();

        var borrador = await servicio.ObtenerPorCitaAsync(citaId);
        Assert.NotNull(borrador);
        Assert.False(borrador!.TieneInspeccionGuardada);
        Assert.True(borrador.CitaEditable);

        var guardado = await servicio.GuardarAsync(new GuardarInspeccionDTO
        {
            CitaId = citaId,
            TipoCarroceria = "suv",
            Kilometraje = 105420,
            NivelCombustiblePorcentaje = 75,
            AsesorNombre = "Carlos Pruebas",
            ObservacionesGenerales = "Vehículo recibido limpio.",
            Marcas = new List<GuardarMarcaAveriaDTO>
            {
                new()
                {
                    Id = "avg-test0001",
                    Categoria = "golpe",
                    X = 24.31m,
                    Y = 12.05m,
                    Tamano = 6.50m,
                    Observacion = "Abolladura defensa delantera"
                }
            },
            ChecklistInterior = new List<GuardarItemInteriorDTO>
            {
                new()
                {
                    Clave = "tablero_testigos",
                    Estado = EstadoItemInspeccion.Observacion,
                    Observacion = "Check engine encendido"
                }
            }
        });

        Assert.True(guardado.TieneInspeccionGuardada);
        Assert.Equal("suv", guardado.TipoCarroceria);
        Assert.Equal(105420, guardado.Kilometraje);
        Assert.Equal(75, guardado.NivelCombustiblePorcentaje);
        Assert.Single(guardado.Marcas);
        Assert.Equal("Frontal", guardado.Marcas[0].Vista);

        var itemTablero = guardado.ChecklistInterior.Single(i => i.Clave == "tablero_testigos");
        Assert.Equal(EstadoItemInspeccion.Observacion, itemTablero.Estado);
        Assert.Equal("Check engine encendido", itemTablero.Observacion);

        await using var context = _fixture.CreateContext();
        var vehiculo = await context.Vehiculo.FindAsync(_fixture.VehiculoId);
        Assert.NotNull(vehiculo);
        Assert.Equal(105420, vehiculo!.Kilometraje);
    }

    [SkippableFact]
    public async Task Mecanico_no_asignado_no_puede_ver_ni_guardar_inspeccion()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var citaId = await InsertarCitaAsync(EstadoCita.EnProceso, _fixture.MecanicoFrenosId);
        var servicio = CrearServicio();

        var ajena = await servicio.ObtenerPorCitaAsync(citaId, _fixture.MecanicoMotorId);
        Assert.Null(ajena);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.GuardarAsync(new GuardarInspeccionDTO
            {
                CitaId = citaId,
                TipoCarroceria = "sedan",
                NivelCombustiblePorcentaje = 50
            }, _fixture.MecanicoMotorId));

        var propia = await servicio.ObtenerPorCitaAsync(citaId, _fixture.MecanicoFrenosId);
        Assert.NotNull(propia);
    }

    [SkippableFact]
    public async Task GuardarAsync_rechaza_citas_finalizadas_o_canceladas()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var citaFinalizada = await InsertarCitaAsync(EstadoCita.Finalizado, _fixture.MecanicoFrenosId);
        var servicio = CrearServicio();

        var lectura = await servicio.ObtenerPorCitaAsync(citaFinalizada);
        Assert.NotNull(lectura);
        Assert.False(lectura!.CitaEditable);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.GuardarAsync(new GuardarInspeccionDTO
            {
                CitaId = citaFinalizada,
                TipoCarroceria = "sedan",
                NivelCombustiblePorcentaje = 50
            }));
    }

    [SkippableFact]
    public async Task GuardarAsync_actualiza_inspeccion_existente_sin_colisiones_de_checklist()
    {
        Skip.IfNot(_fixture.IsAvailable, _fixture.SkipReason ?? "Docker no disponible.");

        var citaId = await InsertarCitaAsync(EstadoCita.Confirmado, _fixture.MecanicoFrenosId);
        var servicio = CrearServicio();

        await servicio.GuardarAsync(new GuardarInspeccionDTO
        {
            CitaId = citaId,
            TipoCarroceria = "sedan",
            NivelCombustiblePorcentaje = 25,
            Marcas = new List<GuardarMarcaAveriaDTO>
            {
                new() { Id = "avg-1111", Categoria = "rayon", X = 50m, Y = 40m, Tamano = 4m }
            }
        }, _fixture.MecanicoFrenosId);

        var segunda = await servicio.GuardarAsync(new GuardarInspeccionDTO
        {
            CitaId = citaId,
            TipoCarroceria = "pickup",
            Kilometraje = 108000,
            NivelCombustiblePorcentaje = 100,
            Marcas = new List<GuardarMarcaAveriaDTO>
            {
                new() { Id = "avg-2222", Categoria = "fractura", X = 75m, Y = 80m, Tamano = 8m }
            },
            ChecklistInterior = new List<GuardarItemInteriorDTO>
            {
                new() { Clave = "kit_emergencia", Estado = EstadoItemInspeccion.Malo, Observacion = "Sin gata" }
            }
        });

        Assert.Equal("pickup", segunda.TipoCarroceria);
        Assert.Single(segunda.Marcas);
        Assert.Equal("avg-2222", segunda.Marcas[0].Id);
        Assert.Equal("Lateral Derecha", segunda.Marcas[0].Vista);

        var resumen = await servicio.ObtenerResumenPorVehiculoAsync(_fixture.VehiculoId);
        Assert.Single(resumen);
        Assert.Equal(1, resumen[0].TotalAverias);
        Assert.Equal(1, resumen[0].ItemsInteriorConHallazgo);
    }

    private async Task LimpiarAsync()
    {
        if (!_fixture.IsAvailable)
            return;

        await using var context = _fixture.CreateContext();
        await context.AuditoriaLogs.ExecuteDeleteAsync();
        await context.Cita.ExecuteDeleteAsync();
    }

    private InspeccionService CrearServicio()
    {
        var factory = new TestDbContextFactory(_fixture.ConnectionString!);
        var reloj = new RelojTaller(TimeProvider.System, TimeZoneInfo.Local);
        var auditoria = new AuditoriaService(
            factory,
            new FakeAuthenticationStateProvider(),
            NullLogger<AuditoriaService>.Instance,
            reloj);

        return new InspeccionService(
            factory,
            NullLogger<InspeccionService>.Instance,
            auditoria,
            reloj);
    }

    private async Task<int> InsertarCitaAsync(EstadoCita estado, int mecanicoId)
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
            Fecha = DateTime.Today.AddDays(1),
            HoraInicio = new TimeOnly(9, 0),
            HoraFin = new TimeOnly(10, 0),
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
}
