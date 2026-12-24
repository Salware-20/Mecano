namespace Mecano.Logica.Interfaces
{
    /// <summary>
    /// Contexto del usuario/taller actual para el aislamiento lógico por <c>TallerId</c>.
    /// Se resuelve desde los claims de la sesión: el administrador global no se filtra;
    /// un usuario autenticado sin taller no ve datos de ningún taller.
    /// Sin usuario autenticado (seeder, design-time, pruebas directas de BD) no se filtra.
    /// </summary>
    public interface ITallerContext
    {
        /// <summary>Taller del usuario actual, o null si no tiene / es admin global.</summary>
        int? TallerId { get; }

        /// <summary>Zona horaria IANA del taller actual (claim), si existe.</summary>
        string? ZonaHoraria { get; }

        bool EsAdminGlobal { get; }
        bool EsDueno { get; }
        string? Rol { get; }
        bool HayUsuarioAutenticado { get; }

        /// <summary>
        /// True cuando las consultas deben filtrarse por <see cref="TallerId"/>.
        /// Es false para anónimos y para el administrador global.
        /// </summary>
        bool AplicarFiltro { get; }
    }
}
