using Mecano.Data;
using Microsoft.EntityFrameworkCore;

namespace Mecano.Tests.Integration;

public sealed class TestDbContextFactory : IDbContextFactory<MySQLDBContext>
{
    private readonly DbContextOptions<MySQLDBContext> _options;

    public TestDbContextFactory(string connectionString)
    {
        _options = new DbContextOptionsBuilder<MySQLDBContext>()
            .UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 41)))
            .Options;
    }

    public MySQLDBContext CreateDbContext() => new(_options);

    public Task<MySQLDBContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());
}
