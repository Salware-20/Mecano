namespace Mecano.Entidad.DTOs
{
    public record AuthenticatedUser(
        int id,
        string email,
        string nombre,
        string rol, // Mecanico, Administrador o Dueño
        bool esAdminGlobal = false,
        int? tallerId = null,
        string? zonaHoraria = null,
        bool esDueno = false
    )
    {
        public int Id => id;
        public string Email => email;
        public string Nombre => nombre;
        public string Rol => rol;
        public bool EsAdminGlobal => esAdminGlobal;
        public int? TallerId => tallerId;
        public string? ZonaHoraria => zonaHoraria;
        public bool EsDueno => esDueno;
    }
}
