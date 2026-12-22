using DataShare.Application.Services;
using DataShare.Infrastructure.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;
using Xunit;

namespace DataShare.Api.Tests;

/// <summary>
/// Démarre la vraie API en mémoire, sans réseau.
/// La base est un vrai PostgreSQL jetable (Docker). Le stockage Garage est remplacé par un faux en mémoire.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public FakeStorage Storage { get; } = new();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        var sql = await File.ReadAllTextAsync(Path.Combine(TestPaths.Root, "database", "init.sql"));
        await using var db = NewContext();
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    /// <summary>Accès direct à la base, pour préparer ou vérifier des données.</summary>
    public DataShareDbContext NewContext() => new(
        new DbContextOptionsBuilder<DataShareDbContext>().UseNpgsql(_postgres.GetConnectionString()).Options);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Réglages obligatoires de l'API. Si un fichier .env existe, ses valeurs passent avant.
        builder.UseSetting("APP_URL", "http://front.test");
        builder.UseSetting("POSTGRES_DB", "inutilise");
        builder.UseSetting("POSTGRES_USER", "inutilise");
        builder.UseSetting("POSTGRES_PASSWORD", "inutilise");
        builder.UseSetting("S3_ENDPOINT", "http://localhost:1");
        builder.UseSetting("S3_REGION", "garage");
        builder.UseSetting("S3_BUCKET", "inutilise");
        builder.UseSetting("S3_ACCESS_KEY", "inutilise");
        builder.UseSetting("S3_SECRET_KEY", "inutilise");
        builder.UseSetting("JWT_SECRET", "une-cle-de-test-d-au-moins-32-caracteres");

        builder.ConfigureTestServices(services =>
        {
            // La base de test remplace celle du .env.
            services.RemoveAll<DbContextOptions<DataShareDbContext>>();
            services.AddDbContext<DataShareDbContext>(options => options.UseNpgsql(_postgres.GetConnectionString()));

            // Le faux stockage remplace Garage.
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage>(Storage);

            // Pas de purge automatique pendant les tests : elle a besoin de Garage.
            services.RemoveAll<IHostedService>();

            // Chaque client de test a sa propre adresse IP (voir TestClients).
            services.AddSingleton<IStartupFilter, TestClients.IpStartupFilter>();
        });
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

/// <summary>Les classes de ce groupe partagent la même API et la même base.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "API";
}
