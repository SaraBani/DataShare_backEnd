namespace DataShare.Application.Commands;

/// <summary>US01 : déposer un fichier et obtenir un lien.</summary>
public sealed record UploadFileCommand(
    Guid OwnerId, string Name, string? MimeType, long Size, Stream Content,
    int ExpiresInDays, string? Password, IReadOnlyList<string> Tags) : ICommand<FileDetails>;
