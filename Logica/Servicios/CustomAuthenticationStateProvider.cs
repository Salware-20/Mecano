using System.Security.Claims;
using Mecano.Data;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Mecano.Logica.Servicios
{
    // Heredamos de RevalidatingServerAuthenticationStateProvider en lugar de AuthenticationStateProvider
    // para evitar el antipatrón de mantener sesiones fantasma en Blazor Server cuando el usuario es desactivado.
    public class CustomAuthenticationStateProvider : RevalidatingServerAuthenticationStateProvider
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public CustomAuthenticationStateProvider(ILoggerFactory loggerFactory, IServiceScopeFactory scopeFactory)
            : base(loggerFactory)
        {
            _scopeFactory = scopeFactory;
        }

        // Revalidamos la sesión en background cada 10 minutos
        protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(10);

        protected override async Task<bool> ValidateAuthenticationStateAsync(
            AuthenticationState authenticationState, CancellationToken cancellationToken)
        {
            var user = authenticationState.User;

            // Si no está autenticado, retornamos true porque es un estado válido (usuario anónimo).
            // La redirección ocurrirá mediante el componente AuthorizeRouteView en la UI, no aquí.
            if (user.Identity is null || !user.Identity.IsAuthenticated)
            {
                return true;
            }

            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return false;
            }

            // Usamos IServiceScopeFactory para evitar inyectar un DbContext/DbFactory que viva
            // todo el ciclo de vida del circuito Blazor, previniendo fugas de memoria.
            using var scope = _scopeFactory.CreateScope();
            var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<MecanoDBContext>>();
            using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

            // Ignoramos los query filters de taller: la revalidación debe encontrar la
            // cuenta por id aunque el ámbito no tenga claims resueltos.
            var admin = await db.Administradors
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(a => a.Taller)
                .FirstOrDefaultAsync(a => a.AdministradorId == userId, cancellationToken);
            
            if (admin is not null) 
            {
                if (!admin.Activo) return false;
                if (admin.EsAdminGlobal) return true;
                return admin.Taller is not null && admin.Taller.Activo;
            }

            // Si no es admin, buscamos en Mecanicos
            var mecanico = await db.Mecanico
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.MecanicoId == userId, cancellationToken);
            
            if (mecanico is not null) 
            {
                if (!mecanico.Activo) return false;
                var taller = await db.Talleres
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.TallerId == mecanico.TallerId, cancellationToken);
                return taller is not null && taller.Activo;
            }

            // Retorna false SOLO si fue eliminado o desactivado
            return false;
        }
    }
}
