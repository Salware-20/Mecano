using System.Security.Claims;
using Mecano.Entidad.Constantes;
using Microsoft.AspNetCore.Components.Authorization;

namespace Mecano.Logica.Servicios
{
    /// <summary>
    /// Implementación de <see cref="Interfaces.ITallerContext"/> que lee los claims
    /// de la sesión actual usando <see cref="AuthenticationStateProvider"/>.
    /// El estado se resuelve una vez por ámbito (circuito/request) y se cachea.
    /// </summary>
    public sealed class TallerContext : Interfaces.ITallerContext
    {
        private readonly AuthenticationStateProvider _authProvider;
        private readonly object _candado = new();
        private bool _resuelto;
        private ClaimsPrincipal? _usuario;

        public TallerContext(AuthenticationStateProvider authProvider)
        {
            _authProvider = authProvider;
        }

        private ClaimsPrincipal? Usuario
        {
            get
            {
                if (_resuelto)
                    return _usuario;

                lock (_candado)
                {
                    if (_resuelto)
                        return _usuario;

                    try
                    {
                        var tarea = _authProvider.GetAuthenticationStateAsync();
                        // En un circuito el estado suele estar ya resuelto (completa al
                        // instante). Fuera de un circuito (arranque/seed o endpoints sin
                        // estado de autenticación) puede lanzar o no completar: en ese
                        // caso se trata como anónimo sin bloquear.
                        if (!tarea.Wait(TimeSpan.FromMilliseconds(500)) ||
                            tarea.Status != TaskStatus.RanToCompletion)
                        {
                            return null;
                        }

                        _usuario = tarea.Result?.User;
                        _resuelto = true;
                    }
                    catch
                    {
                        _usuario = null;
                        _resuelto = true;
                    }
                    return _usuario;
                }
            }
        }

        public bool HayUsuarioAutenticado => Usuario?.Identity?.IsAuthenticated == true;

        public bool EsAdminGlobal =>
            HayUsuarioAutenticado &&
            string.Equals(Usuario?.FindFirst(ClaimsApp.EsAdminGlobal)?.Value, "true", StringComparison.OrdinalIgnoreCase);

        public string? Rol =>
            HayUsuarioAutenticado ? Usuario?.FindFirst(ClaimTypes.Role)?.Value : null;

        public bool EsDueno =>
            HayUsuarioAutenticado && string.Equals(Rol, Roles.Dueno, StringComparison.Ordinal);

        public int? TallerId
        {
            get
            {
                if (!HayUsuarioAutenticado)
                    return null;

                var valor = Usuario?.FindFirst(ClaimsApp.TallerId)?.Value;
                return int.TryParse(valor, out var id) && id > 0 ? id : null;
            }
        }

        public string? ZonaHoraria =>
            HayUsuarioAutenticado ? Usuario?.FindFirst(ClaimsApp.ZonaHoraria)?.Value : null;

        /// <summary>
        /// El filtro se aplica a cualquier usuario autenticado que no sea admin global.
        /// Si un usuario autenticado no tiene taller, el filtro usa un id inexistente
        /// (-1) para no exponer datos de ningún taller.
        /// </summary>
        public bool AplicarFiltro => HayUsuarioAutenticado && !EsAdminGlobal;
    }
}
