using DataShare.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace DataShare.Infrastructure.Tests.Database;

/// <summary>Un vrai PostgreSQL jetable, lancé dans Docker, avec les tables de init.sql.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        var sql = await File.ReadAllTextAsync(Path.Combine(TestPaths.Root, "database", "init.sql"));
        await using var db = NewContext();
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    /// <summary>Un nouveau contexte à chaque fois, comme une nouvelle requête HTTP.</summary>
    public DataShareDbContext NewContext() => new(
        new DbContextOptionsBuilder<DataShareDbContext>().UseNpgsql(_container.GetConnectionString()).Options);

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

/// <summary>Les classes de ce groupe partagent le même conteneur.</summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}
