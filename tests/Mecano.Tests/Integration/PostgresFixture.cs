using System.Diagnostics;
using Mecano.Data;
using Mecano.Entidad.Clases;
using Mecano.Entidad.Constantes;
using Mecano.Logica.Utilidades;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Mecano.Tests.Integration;

/// <summary>
/// Levanta un PostgreSQL 17 efímero con Testcontainers, aplica las migraciones reales
/// y siembra el mínimo necesario para probar los servicios de citas.
/// Si Docker no está disponible, las pruebas se omiten en lugar de fallar.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private DbContextOptions<MecanoDBContext>? _options;

    public string? ConnectionString { get; private set; }
    public string? SkipReason { get; private set; }
    public bool IsAvailable => ConnectionString is not null;

    public int CategoriaFrenosId { get; private set; }
    public int CategoriaMotorId { get; private set; }
    public int ServicioFrenosId { get; private set; }
    public int ServicioMotorId { get; private set; }
    public int ServicioInactivoId { get; private set; }
    public int MecanicoFrenosId { get; private set; }
    public int MecanicoFrenosInactivoId { get; private set; }
    public int MecanicoMotorId { get; private set; }
    public int ClienteId { get; private set; }
    public int VehiculoId { get; private set; }
    public int TallerId { get; private set; }
    public int SucursalId { get; private set; }

    public async Task InitializeAsync()
    {
        if (!await DockerDisponibleAsync())
        {
            SkipReason = "Docker no está disponible. Inicia Docker Desktop para ejecutar las pruebas de integración.";
            return;
        }

        try
        {
            _container = new PostgreSqlBuilder("postgres:17-alpine")
                .WithDatabase("mecano_tests")
                .WithUsername("mecano")
                .WithPassword("MecanoTest123!")
                .Build();

            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
            _options = new DbContextOptionsBuilder<MecanoDBContext>()
                .UseNpgsql(ConnectionString)
                .Options;

            await using var context = CreateContext();
            await context.Database.MigrateAsync();
            await SeedAsync(context);
        }
        catch (Exception ex)
        {
            SkipReason = $"No se pudo preparar PostgreSQL de pruebas: {ex.Message}";
            ConnectionString = null;
            await DisposeAsync();
        }
    }

    public MecanoDBContext CreateContext()
    {
        if (_options is null)
        {
            throw new InvalidOperationException("El contenedor de PostgreSQL no está disponible.");
        }

        return new MecanoDBContext(_options);
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
            _container = null;
        }
    }

    private async Task SeedAsync(MecanoDBContext context)
    {
        var taller = new Taller
        {
            Nombre = "Taller Pruebas",
            ZonaHoraria = "America/Costa_Rica",
            Activo = true,
            FechaCreacion = DateTime.Now
        };
        context.Talleres.Add(taller);
        await context.SaveChangesAsync();
        TallerId = taller.TallerId;

        var sucursal = new Sucursal
        {
            TallerId = taller.TallerId,
            Nombre = "Sucursal Principal",
            EsPrincipal = true,
            Activa = true,
            FechaCreacion = DateTime.Now
        };
        context.Sucursales.Add(sucursal);
        await context.SaveChangesAsync();
        SucursalId = sucursal.SucursalId;

        var frenos = new Categoria { TallerId = taller.TallerId, Nombre = "Frenos", Descripcion = "Sistema de frenos" };
        var motor = new Categoria { TallerId = taller.TallerId, Nombre = "Motor", Descripcion = "Sistema de motor" };
        context.Categorias.AddRange(frenos, motor);
        await context.SaveChangesAsync();

        CategoriaFrenosId = frenos.CategoriaId;
        CategoriaMotorId = motor.CategoriaId;

        var servicioFrenos = new Servicio
        {
            TallerId = taller.TallerId,
            Nombre = "Cambio de pastillas",
            Precio = 25000,
            DuracionMinutos = 60,
            Activo = true,
            CategoriaId = frenos.CategoriaId
        };
        var servicioMotor = new Servicio
        {
            TallerId = taller.TallerId,
            Nombre = "Alineación",
            Precio = 30000,
            DuracionMinutos = 60,
            Activo = true,
            CategoriaId = motor.CategoriaId
        };
        var servicioInactivo = new Servicio
        {
            TallerId = taller.TallerId,
            Nombre = "Servicio descontinuado",
            Precio = 10000,
            DuracionMinutos = 30,
            Activo = false,
            CategoriaId = frenos.CategoriaId
        };
        context.Servicio.AddRange(servicioFrenos, servicioMotor, servicioInactivo);
        await context.SaveChangesAsync();

        ServicioFrenosId = servicioFrenos.ServicioId;
        ServicioMotorId = servicioMotor.ServicioId;
        ServicioInactivoId = servicioInactivo.ServicioId;

        var hash = PasswordHasher.Hash("Mecanico123*");
        var carlos = new Mecanico
        {
            TallerId = taller.TallerId,
            Nombre = "Carlos Pruebas",
            Email = "carlos.pruebas@mecano.cr",
            HashPassword = hash,
            Telefono = "88880001",
            EspecialidadId = frenos.CategoriaId,
            Activo = true
        };
        var pedro = new Mecanico
        {
            TallerId = taller.TallerId,
            Nombre = "Pedro Inactivo",
            Email = "pedro.pruebas@mecano.cr",
            HashPassword = hash,
            Telefono = "88880002",
            EspecialidadId = frenos.CategoriaId,
            Activo = false,
            MotivoDesactivacion = "Prueba de integración"
        };
        var maria = new Mecanico
        {
            TallerId = taller.TallerId,
            Nombre = "María Pruebas",
            Email = "maria.pruebas@mecano.cr",
            HashPassword = hash,
            Telefono = "88880003",
            EspecialidadId = motor.CategoriaId,
            Activo = true
        };
        context.Mecanico.AddRange(carlos, pedro, maria);
        await context.SaveChangesAsync();

        MecanicoFrenosId = carlos.MecanicoId;
        MecanicoFrenosInactivoId = pedro.MecanicoId;
        MecanicoMotorId = maria.MecanicoId;

        var cliente = new Cliente
        {
            TallerId = taller.TallerId,
            CedulaIdentidad = "101110111",
            TipoIdentificacion = TipoIdentificacion.Nacional,
            NombreCompleto = "Cliente de Pruebas",
            Telefono = "88888888",
            Correo = "cliente.pruebas@example.com",
            Activo = true
        };
        context.Cliente.Add(cliente);
        await context.SaveChangesAsync();

        ClienteId = cliente.ClienteId;

        var vehiculo = new Vehiculo
        {
            TallerId = taller.TallerId,
            ClienteId = cliente.ClienteId,
            Placa = "ABC123",
            Marca = "Toyota",
            Modelo = "Corolla",
            Anio = 2020,
            Kilometraje = 100000,
            Color = "Blanco",
            Activo = true
        };
        context.Vehiculo.Add(vehiculo);
        await context.SaveChangesAsync();

        VehiculoId = vehiculo.VehiculoId;
    }

    private static async Task<bool> DockerDisponibleAsync()
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo("docker", "info")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await process.WaitForExitAsync(timeout.Token);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}

[CollectionDefinition("Postgres")]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
}
