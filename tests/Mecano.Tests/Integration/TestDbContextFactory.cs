using Mecano.Data;
using Microsoft.EntityFrameworkCore;

namespace Mecano.Tests.Integration;

public sealed class TestDbContextFactory : IDbContextFactory<MecanoDBContext>
{
    private readonly DbContextOptions<MecanoDBContext> _options;

    public TestDbContextFactory(string connectionString)
    {
        _options = new DbContextOptionsBuilder<MecanoDBContext>()
            .UseNpgsql(connectionString)
            .Options;
    }

    public MecanoDBContext CreateDbContext() => new(_options);

    public Task<MecanoDBContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());
}
