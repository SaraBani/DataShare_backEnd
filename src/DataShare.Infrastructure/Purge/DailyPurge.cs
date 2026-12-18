using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Infrastructure.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DataShare.Infrastructure.Purge;

/// <summary>Lance la purge au démarrage, puis toutes les 24 heures.</summary>
internal sealed class DailyPurge(IServiceScopeFactory scopes, S3FileStorage storage, ILogger<DailyPurge> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1));
        do
        {
            try
            {
                await storage.CleanInterruptedUploadsAsync(ct);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                logger.LogWarning(error, "Garage n'a pas accepté la règle de nettoyage des envois interrompus.");
            }

            try
            {
                await PurgeAsync(ct);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Base arrêtée, par exemple : on réessaiera demain sans arrêter l'API.
                logger.LogError(error, "La purge a échoué.");
            }
        }
        while (await timer.WaitForNextTickAsync(ct));
    }

    private async Task PurgeAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var handler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<PurgeExpiredFilesCommand, PurgeResult>>();

        var result = await handler.HandleAsync(new PurgeExpiredFilesCommand(), ct);

        logger.LogInformation("Purge terminée : {Deleted} fichier(s) supprimé(s).", result.Deleted);
        foreach (var failure in result.Failures)
            logger.LogError(failure.Error, "Fichier {FileId} non purgé.", failure.FileId);
    }
}
