using ApexCharts;
using Mecano.Components;
using Mecano.Components.Shared;
using Mecano.Data;
using Mecano.Endpoints;
using Mecano.Entidad.Constantes;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Mecano.Logica.Servicios;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using System.IO;

var builder = WebApplication.CreateBuilder(args);

// Reloj canónico por defecto (zona configurada). El reloj efectivo de cada
// petición/circuito (RelojTenant) usa la zona horaria del taller del usuario.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var idZona = configuration["ZonaHoraria"];

    if (string.IsNullOrWhiteSpace(idZona))
        idZona = "America/Costa_Rica";

    try
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById(idZona);
        return new RelojTaller(sp.GetRequiredService<TimeProvider>(), zona);
    }
    catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
    {
        throw new InvalidOperationException(
            $"La zona horaria '{idZona}' configurada en 'ZonaHoraria' no existe en este servidor. " +
            "Use un identificador IANA, por ejemplo 'America/Costa_Rica'.", ex);
    }
});
builder.Services.AddScoped<ITallerContext, TallerContext>();
builder.Services.AddScoped<IReloj, RelojTenant>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
Console.WriteLine($"Archivos cargados: {string.Join(", ", builder.Configuration.Sources.Select(s => s.ToString()))}");

// Configuración de Data Protection - Persistir llaves en disco en ruta "App_Data/Keys"
var keysPath = Path.Combine(Directory.GetCurrentDirectory(), "App_Data/Keys");
if (!Directory.Exists(keysPath))
{
    Directory.CreateDirectory(keysPath);
}
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysPath));

builder.Services.AddDbContextFactory<MecanoDBContext>(
    DbContextOptions => {
        DbContextOptions.UseNpgsql(connectionString)
            .LogTo(Console.WriteLine, LogLevel.Information);
            
        // Seguridad: Protegemos la exposición de datos sensibles sólo para desarrollo
        if (builder.Environment.IsDevelopment())
        {
            DbContextOptions.EnableSensitiveDataLogging()
                            .EnableDetailedErrors();
        }
    },
    ServiceLifetime.Scoped);

// 1. Configuración de Autenticación por Cookies
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/acceso-denegado";
    });

// 2. Configuración de Autorización y Políticas
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Administrador", policy => policy.RequireRole(Roles.Administrador));
    options.AddPolicy("AdminGlobal", policy => 
        policy.RequireRole(Roles.Administrador).RequireClaim("EsAdminGlobal", "true"));
    options.AddPolicy("GestionAdmins", policy => policy.RequireAssertion(ctx =>
        ctx.User.IsInRole(Roles.Dueno)
        || (ctx.User.IsInRole(Roles.Administrador) && ctx.User.HasClaim("EsAdminGlobal", "true"))));
});

// 3. Configuración de Blazor Auth
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();

// Register application services
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IVehiculoService, VehiculoService>();
builder.Services.AddScoped<IServicioService, ServicioService>();
builder.Services.AddScoped<IMecanicoService, MecanicoService>();
builder.Services.AddScoped<ICitaService, CitaService>();
builder.Services.AddScoped<IInspeccionService, InspeccionService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddApexCharts(); // Servicio opcional de ApexCharts (localización/globales).
builder.Services.AddScoped<ThemeState>(); // Tema claro/oscuro compartido en el circuito.
builder.Services.AddScoped<ICalendarQueryService, CalendarQueryService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ICategoriaService, CategoriaService>();
builder.Services.AddScoped<IRepuestoService, RepuestoService>();
builder.Services.AddScoped<ICitaRepuestoService, CitaRepuestoService>();
builder.Services.AddScoped<IComentarioService, ComentarioService>();
builder.Services.AddScoped<IAuthServices, AuthServices>();
builder.Services.AddScoped<IAdministradorService, AdministradorService>();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<ISucursalService, SucursalService>();

builder.Services.AddScoped<DbSeeder>();

var app = builder.Build();

// Seed data
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DbSeeder>();
    await seeder.InitializeAsync();
    await seeder.SeedAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
// Páginas de estado para el sitio (404, 403, etc.) re-ejecutadas hacia /not-found.
// Se excluye /api/*: re-ejecutar una respuesta de la API (p. ej. el 401 del login)
// contra un endpoint de componente Blazor la convertiría en un 400 engañoso
// ("The request has an incorrect Content-type."), porque Blazor intenta leer el
// cuerpo del POST como formulario. Los endpoints de API deben responder su propio
// código/estado sin re-ejecución.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    rama => rama.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));

// Routing explícito DESPUÉS de las páginas de estado: el reexecute necesita
// volver a resolver el endpoint de /not-found. Si WebApplication inserta
// UseRouting al inicio del pipeline, el reexecute corre con endpoint nulo y el
// 404 sale con cuerpo vacío (el navegador muestra su propia página de error).
app.UseRouting();

// app.UseHttpsRedirection(); // Desactivado para entornos compartidos HTTP en SmarterASP.NET

app.UseAntiforgery();

// Middlewares en el Pipeline
app.UseAuthentication();
app.UseAuthorization();

// Mapeo de Endpoints de Autenticación Minimal API
app.MapAuthEndpoints();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
