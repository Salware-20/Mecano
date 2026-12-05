using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Mecano.Tests.Integration;

/// <summary>
/// Fuera de un circuito Blazor no hay usuario autenticado. La auditoría conserva
/// los datos que recibe y no intenta resolver claims.
/// </summary>
public sealed class FakeAuthenticationStateProvider : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonymous =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
        => Task.FromResult(Anonymous);
}
