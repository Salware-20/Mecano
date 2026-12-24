namespace Mecano.Entidad.Constantes
{
    // Centralizamos los roles para evitar "magic strings" propensas a errores tipográficos.
    public static class Roles
    {
        public const string Administrador = "Administrador";
        public const string Mecanico = "Mecanico";
        /// <summary>Dueño del taller: gestiona su taller, sus administradores, sucursales y auditoría.</summary>
        public const string Dueno = "Dueño";

        /// <summary>Roles con acceso a la gestión del taller (dueño y administradores).</summary>
        public const string Gestion = Administrador + "," + Dueno;
    }
}
