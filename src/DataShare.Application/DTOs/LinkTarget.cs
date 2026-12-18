namespace DataShare.Application.DTOs;

/// <summary>Les informations nécessaires pour ouvrir un lien.</summary>
public sealed record LinkTarget(
    string Name, string MimeType, long Size, DateTimeOffset ExpiresAt, string? PasswordHash, string StorageKey);
