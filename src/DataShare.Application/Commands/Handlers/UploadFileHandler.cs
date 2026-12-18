using System.Buffers.Text;
using System.Security.Cryptography;
using DataShare.Domain.Files;

namespace DataShare.Application.Commands.Handlers;

public sealed class UploadFileHandler(
    IFileRepository files, IFileStorage storage, IPasswordHasher hasher, TimeProvider clock)
    : ICommandHandler<UploadFileCommand, FileDetails>
{
    public async Task<FileDetails> HandleAsync(UploadFileCommand command, CancellationToken ct)
    {
        var password = string.IsNullOrEmpty(command.Password) ? null : command.Password;
        if (password is not null) FileRules.CheckPassword(password);

        var file = SharedFile.Create(
            command.OwnerId, NewLinkToken(), command.Name, command.MimeType, command.Size,
            command.ExpiresInDays, password is null ? null : hasher.Hash(password),
            command.Tags, clock.GetUtcNow());

        await storage.SaveAsync(file.StorageKey, command.Content, ct);
        try
        {
            await files.AddAsync(file, ct);
        }
        catch
        {
            await storage.DeleteAsync(file.StorageKey, CancellationToken.None);
            throw;
        }

        return new FileDetails(
            file.Id, file.Name, file.MimeType, file.Size, file.CreatedAt, file.ExpiresAt,
            IsExpired: false, file.IsPasswordProtected, [.. file.Tags.Select(tag => tag.Label)], file.LinkToken);
    }

    /// <summary>32 octets aléatoires, soit 43 caractères impossibles à deviner.</summary>
    private static string NewLinkToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
}
