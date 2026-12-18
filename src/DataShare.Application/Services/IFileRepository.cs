using DataShare.Domain.Files;

namespace DataShare.Application.Services;

/// <summary>Côté commandes : charge et modifie les fichiers complets.</summary>
public interface IFileRepository
{
    Task AddAsync(SharedFile file, CancellationToken ct);
    Task<SharedFile?> FindOwnedAsync(Guid fileId, Guid ownerId, CancellationToken ct);
    Task<IReadOnlyList<SharedFile>> ListExpiredAsync(DateTimeOffset now, CancellationToken ct);

    /// <summary>Sans erreur si le fichier a déjà été supprimé.</summary>
    Task RemoveAsync(SharedFile file, CancellationToken ct);
}
