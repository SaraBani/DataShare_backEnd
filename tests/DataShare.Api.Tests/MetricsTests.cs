using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Xunit;

namespace DataShare.Api.Tests;

/// <summary>Chaque requête laisse une ligne de log : route, code, durée et taille des données.</summary>
[Collection(ApiCollection.Name)]
public sealed class MetricsTests : IDisposable
{
    private readonly LogCollector _logs = new();
    private readonly WebApplicationFactory<Program> _api;

    public MetricsTests(ApiFactory api) =>
        // La même API de test, avec en plus un collecteur qui garde les logs en mémoire.
        _api = api.WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddProvider(_logs)));

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Un_envoi_note_la_route_le_code_la_duree_et_la_taille_recue()
    {
        var owner = _api.NewClient();
        await owner.SignUpAndLogInAsync();

        await owner.UploadOkAsync();

        var log = await WaitForLogAsync("POST", "api/v1/files");
        Assert.Equal(201, log["StatusCode"]);
        Assert.True((double)log["ElapsedMs"]! > 0);
        // Le formulaire contient le fichier, plus quelques lignes d'en-tête.
        Assert.True((long)log["RequestBytes"]! > Files.Content.Length);
        // La réponse JSON n'a pas de taille annoncée : le middleware la compte.
        Assert.True((long)log["ResponseBytes"]! > 0);
    }

    [Fact]
    public async Task Un_telechargement_note_la_taille_envoyee_sans_jamais_ecrire_le_lien()
    {
        var owner = _api.NewClient();
        await owner.SignUpAndLogInAsync();
        var file = await owner.UploadOkAsync();

        (await _api.NewClient().GetAsync($"/api/v1/links/{file.LinkToken}/content")).EnsureSuccessStatusCode();

        var log = await WaitForLogAsync("GET", "api/v1/links/{token}/content");
        Assert.Equal(200, log["StatusCode"]);
        Assert.Equal((long)Files.Content.Length, log["ResponseBytes"]);
        // Le lien donne accès au fichier : il ne doit apparaître dans aucun log.
        Assert.DoesNotContain(_logs.Entries, entry => entry.Message.Contains(file.LinkToken));
    }

    /// <summary>La ligne est écrite juste après la réponse : on l'attend un peu.</summary>
    private async Task<IReadOnlyDictionary<string, object?>> WaitForLogAsync(string method, string route)
    {
        for (var i = 0; i < 50; i++)
        {
            var entry = _logs.Entries.FirstOrDefault(e =>
                Equals(e.Values.GetValueOrDefault("Method"), method) && Equals(e.Values.GetValueOrDefault("Route"), route));
            if (entry is not null) return entry.Values;
            await Task.Delay(100);
        }
        throw new Xunit.Sdk.XunitException($"Aucun log pour {method} /{route}.");
    }
}

/// <summary>Un fournisseur de logs qui garde en mémoire les lignes du middleware de métriques.</summary>
public sealed class LogCollector : ILoggerProvider
{
    public ConcurrentQueue<LogEntry> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName) => new Collector(this, categoryName);

    public void Dispose() { }

    private sealed class Collector(LogCollector owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (category != "DataShare.Metrics") return;
            var values = (state as IEnumerable<KeyValuePair<string, object?>>)?.ToDictionary(p => p.Key, p => p.Value) ?? [];
            owner.Entries.Enqueue(new LogEntry(formatter(state, exception), values));
        }
    }
}

public sealed record LogEntry(string Message, IReadOnlyDictionary<string, object?> Values);
