using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace DataShare.Infrastructure.Database;

internal sealed class FileRepository(DataShareDbContext db) : IFileRepository
{
    public async Task AddAsync(SharedFile file, CancellationToken ct)
    {
        db.Files.Add(file);
        await db.SaveChangesAsync(ct);
    }

    public Task<SharedFile?> FindOwnedAsync(Guid fileId, Guid ownerId, CancellationToken ct) =>
        db.Files.SingleOrDefaultAsync(file => file.Id == fileId && file.OwnerId == ownerId, ct);

    public async Task<IReadOnlyList<SharedFile>> ListExpiredAsync(DateTimeOffset now, CancellationToken ct) =>
        await db.Files.Where(file => file.ExpiresAt <= now).ToListAsync(ct);

    public async Task RemoveAsync(SharedFile file, CancellationToken ct)
    {
        db.Files.Remove(file);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
        }
    }
}
