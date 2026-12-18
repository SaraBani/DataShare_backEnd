namespace DataShare.Application.DTOs;

/// <summary>Ce que le propriétaire voit de son fichier.</summary>
public sealed record FileDetails(
    Guid Id, string Name, string MimeType, long Size,
    DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt,
    bool IsExpired, bool PasswordProtected, IReadOnlyList<string> Tags, string LinkToken);
