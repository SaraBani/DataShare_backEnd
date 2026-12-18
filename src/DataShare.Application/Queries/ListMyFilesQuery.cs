namespace DataShare.Application.Queries;

/// <summary>US05 : voir l'historique de ses fichiers.</summary>
public sealed record ListMyFilesQuery(Guid OwnerId, FileStatusFilter Status, string? Tag)
    : IQuery<IReadOnlyList<FileDetails>>;
