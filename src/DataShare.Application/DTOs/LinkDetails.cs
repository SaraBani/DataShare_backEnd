namespace DataShare.Application.DTOs;

public sealed record LinkDetails(
    string Name, string MimeType, long Size, DateTimeOffset ExpiresAt, bool PasswordProtected);
