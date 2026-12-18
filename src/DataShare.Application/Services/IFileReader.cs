namespace DataShare.Application.Services;

/// <summary>Côté requêtes : lit seulement les informations à afficher.</summary>
public interface IFileReader
{
    Task<IReadOnlyList<FileDetails>> ListOwnedAsync(
        Guid ownerId, FileStatusFilter status, string? tag, DateTimeOffset now, CancellationToken ct);

    Task<LinkTarget?> FindLinkAsync(string linkToken, CancellationToken ct);
}
