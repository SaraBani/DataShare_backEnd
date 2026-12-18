namespace DataShare.Application.Commands.Handlers;

public sealed class PurgeExpiredFilesHandler(IFileRepository files, IFileStorage storage, TimeProvider clock)
    : ICommandHandler<PurgeExpiredFilesCommand, PurgeResult>
{
    public async Task<PurgeResult> HandleAsync(PurgeExpiredFilesCommand command, CancellationToken ct)
    {
        var deleted = 0;
        var failures = new List<PurgeFailure>();

        foreach (var file in await files.ListExpiredAsync(clock.GetUtcNow(), ct))
        {
            try
            {
                await storage.DeleteAsync(file.StorageKey, ct);
                await files.RemoveAsync(file, ct);
                deleted++;
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                failures.Add(new PurgeFailure(file.Id, error));
            }
        }

        return new PurgeResult(deleted, failures);
    }
}
