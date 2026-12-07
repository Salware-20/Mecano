using System;
using Mecano.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Mecano.Data
{
    /// <summary>
    /// Fábrica para las herramientas de diseño de EF Core (<c>dotnet ef</c>).
    /// Evita arrancar la aplicación y leer <c>appsettings.json</c>: la cadena de
    /// diseño sale de la variable <c>MECANO_DESIGN_CONNECTION</c> o, si no existe,
    /// de una cadena ficticia. Ninguna de las dos se usa en ejecución.
    /// </summary>
    public sealed class MySQLDBContextFactory : IDesignTimeDbContextFactory<MySQLDBContext>
    {
        private const string CadenaDiseno =
            "Server=localhost;Port=3306;Database=mecano_design;User Id=mecano_design;Password=mecano_design;";

        public MySQLDBContext CreateDbContext(string[] args)
        {
            var connectionString =
                Environment.GetEnvironmentVariable("MECANO_DESIGN_CONNECTION") ?? CadenaDiseno;

            var options = new DbContextOptionsBuilder<MySQLDBContext>()
                .UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 41)))
                .Options;

            return new MySQLDBContext(options);
        }
    }
}
