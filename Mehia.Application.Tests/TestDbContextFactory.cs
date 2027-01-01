using Mehia.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Mehia.Application.Tests;

internal sealed class TestDbContextFactory(string dbName) : IDbContextFactory<DB_MehiaDbContext>
{
    private readonly DbContextOptions<DB_MehiaDbContext> _options =
        new DbContextOptionsBuilder<DB_MehiaDbContext>()
            .UseInMemoryDatabase(dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

    public DB_MehiaDbContext CreateDbContext() => new(_options);

    public Task<DB_MehiaDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(CreateDbContext());
}
