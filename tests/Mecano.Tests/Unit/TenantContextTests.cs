using System.Security.Claims;
using Mecano.Entidad.Constantes;
using Mecano.Entidad.Utilidades;
using Mecano.Logica.Interfaces;
using Mecano.Logica.Servicios;
using Microsoft.AspNetCore.Components.Authorization;

namespace Mecano.Tests.Unit;

public class TenantContextTests
{
    private sealed class FakeAuthProvider : AuthenticationStateProvider
    {
        private readonly ClaimsPrincipal _user;

        public FakeAuthProvider(ClaimsPrincipal user) => _user = user;

        public override Task<AuthenticationState> GetAuthenticationStateAsync()
            => Task.FromResult(new AuthenticationState(_user));
    }

    private sealed class ContextoFijo : ITallerContext
    {
        public int? TallerId { get; init; }
        public string? ZonaHoraria { get; init; }
        public bool EsAdminGlobal { get; init; }
        public bool EsDueno { get; init; }
        public string? Rol { get; init; }
        public bool HayUsuarioAutenticado { get; init; } = true;
        public bool AplicarFiltro => HayUsuarioAutenticado && !EsAdminGlobal;
    }

    private sealed class RelojFijo(DateTimeOffset utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }

    private static ClaimsPrincipal CrearUsuario(params Claim[] claims)
    {
        var identidad = new ClaimsIdentity(claims, "Test");
        return new ClaimsPrincipal(identidad);
    }

    private static ClaimsPrincipal CrearAnonimo() =>
        new(new ClaimsIdentity());

    private static ClaimsPrincipal UsuarioDueno() =>
        CrearUsuario(
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Role, Roles.Dueno),
            new Claim(ClaimsApp.TallerId, "7"),
            new Claim(ClaimsApp.ZonaHoraria, "America/Costa_Rica"));

    private static ClaimsPrincipal UsuarioDueno(string tallerId = "7", string zona = "America/Costa_Rica") =>
        CrearUsuario(
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Role, Roles.Dueno),
            new Claim(ClaimsApp.TallerId, tallerId),
            new Claim(ClaimsApp.ZonaHoraria, zona));

    private static ClaimsPrincipal UsuarioAdminGlobal() =>
        CrearUsuario(
            new Claim(ClaimTypes.NameIdentifier, "2"),
            new Claim(ClaimTypes.Role, Roles.Administrador),
            new Claim(ClaimsApp.EsAdminGlobal, "true"));

    private static RelojTaller RelojBase(DateTimeOffset utc)
    {
        var zona = TimeZoneInfo.CreateCustomTimeZone("DefaultUTC", TimeSpan.Zero, "DefaultUTC", "DefaultUTC");
        return new RelojTaller(new RelojFijo(utc), zona);
    }

    [Fact]
    public void Anonimo_no_filtra_y_no_es_admin_ni_dueno()
    {
        var contexto = new TallerContext(new FakeAuthProvider(CrearAnonimo()));

        Assert.False(contexto.HayUsuarioAutenticado);
        Assert.False(contexto.AplicarFiltro);
        Assert.Null(contexto.TallerId);
        Assert.Null(contexto.ZonaHoraria);
        Assert.Null(contexto.Rol);
        Assert.False(contexto.EsDueno);
        Assert.False(contexto.EsAdminGlobal);
    }

    [Fact]
    public void Dueno_lee_claims_de_taller_y_zona()
    {
        var contexto = new TallerContext(new FakeAuthProvider(UsuarioDueno()));

        Assert.True(contexto.HayUsuarioAutenticado);
        Assert.True(contexto.AplicarFiltro);
        Assert.Equal(7, contexto.TallerId);
        Assert.Equal("America/Costa_Rica", contexto.ZonaHoraria);
        Assert.Equal(Roles.Dueno, contexto.Rol);
        Assert.True(contexto.EsDueno);
        Assert.False(contexto.EsAdminGlobal);
    }

    [Fact]
    public void Admin_global_no_se_filtra_aunque_falte_el_taller()
    {
        var contexto = new TallerContext(new FakeAuthProvider(UsuarioAdminGlobal()));

        Assert.True(contexto.HayUsuarioAutenticado);
        Assert.True(contexto.EsAdminGlobal);
        Assert.False(contexto.AplicarFiltro);
        Assert.Null(contexto.TallerId);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-3")]
    public void TallerId_invalido_queda_nulo_pero_mantiene_filtro(string tallerId)
    {
        var contexto = new TallerContext(new FakeAuthProvider(
            CrearUsuario(
                new Claim(ClaimTypes.Role, Roles.Administrador),
                new Claim(ClaimsApp.TallerId, tallerId))));

        Assert.True(contexto.AplicarFiltro);
        Assert.Null(contexto.TallerId);
    }

    [Fact]
    public void RelojTenant_usa_la_zona_del_taller_sobre_la_por_defecto()
    {
        // 02:00 UTC del 7 de diciembre son las 20:00 del 6 en Costa Rica (UTC-6).
        var utc = new DateTimeOffset(2026, 12, 7, 2, 0, 0, TimeSpan.Zero);
        IReloj reloj = new RelojTenant(
            new RelojFijo(utc),
            RelojBase(utc),
            new ContextoFijo { TallerId = 1, ZonaHoraria = "America/Costa_Rica" });

        Assert.Equal(new DateTime(2026, 12, 6, 20, 0, 0), reloj.Ahora);
        Assert.Equal(new DateTime(2026, 12, 6), reloj.Hoy);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Zona/Inexistente")]
    public void RelojTenant_cae_al_reloj_por_defecto_si_la_zona_no_es_valida(string? zona)
    {
        var utc = new DateTimeOffset(2026, 12, 7, 2, 0, 0, TimeSpan.Zero);
        IReloj reloj = new RelojTenant(
            new RelojFijo(utc),
            RelojBase(utc),
            new ContextoFijo { TallerId = 1, ZonaHoraria = zona });

        Assert.Equal(new DateTime(2026, 12, 7, 2, 0, 0), reloj.Ahora);
    }
}
