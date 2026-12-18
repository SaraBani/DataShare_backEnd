using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using Microsoft.EntityFrameworkCore;

namespace DataShare.Infrastructure.Database;

internal sealed class FileReader(DataShareDbContext db) : IFileReader
{
    public async Task<IReadOnlyList<FileDetails>> ListOwnedAsync(
        Guid ownerId, FileStatusFilter status, string? tag, DateTimeOffset now, CancellationToken ct)
    {
        var files = db.Files.AsNoTracking().Where(file => file.OwnerId == ownerId);

        files = status switch
        {
            FileStatusFilter.Valid => files.Where(file => file.ExpiresAt > now),
            FileStatusFilter.Expired => files.Where(file => file.ExpiresAt <= now),
            _ => files,
        };

        // filtre de l'historique par tag
        if (tag is not null)
            files = files.Where(file => file.Tags.Any(t => t.Label == tag));

        return await files
            .OrderByDescending(file => file.CreatedAt)
            .Select(file => new FileDetails(
                file.Id,
                file.Name,
                file.MimeType,
                file.Size,
                file.CreatedAt,
                file.ExpiresAt,
                file.ExpiresAt <= now,
                file.PasswordHash != null,
                file.Tags.Select(t => t.Label).ToList(),
                file.LinkToken))
            .ToListAsync(ct);
    }

    public Task<LinkTarget?> FindLinkAsync(string linkToken, CancellationToken ct) =>
        db.Files.AsNoTracking()
            .Where(file => file.LinkToken == linkToken)
            .Select(file => new LinkTarget(
                file.Name, file.MimeType, file.Size, file.ExpiresAt, file.PasswordHash, file.StorageKey))
            .SingleOrDefaultAsync(ct);
}
