namespace DataShare.Application.Commands.Handlers;

public sealed class DeleteFileHandler(IFileRepository files, IFileStorage storage)
    : ICommandHandler<DeleteFileCommand, Nothing>
{
    public async Task<Nothing> HandleAsync(DeleteFileCommand command, CancellationToken ct)
    {
        var file = await files.FindOwnedAsync(command.FileId, command.OwnerId, ct)
            ?? throw new AppException(AppError.FileNotFound, "Fichier introuvable.");

        await storage.DeleteAsync(file.StorageKey, ct);
        await files.RemoveAsync(file, ct);
        return default;
    }
}
