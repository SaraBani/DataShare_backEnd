using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Domain.Files;
using DataShare.Domain.Users;

namespace DataShare.Application.Tests;

// Versions simplifiées de PostgreSQL, de Garage, etc. Les tests tournent sans rien installer.

internal sealed class FakeClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class FakeHasher : IPasswordHasher
{
    public string Hash(string password) => $"hash:{password}";
    public bool Verify(string hash, string password) => hash == $"hash:{password}";
}

internal sealed class FakeTokens : IAccessTokenIssuer, IDownloadTickets
{
    public IssuedToken Issue(User user) => new($"jwt:{user.Id}", 3600);
    public IssuedToken Issue(string linkToken) => new($"ticket:{linkToken}", 300);
    public bool IsValid(string ticket, string linkToken) => ticket == $"ticket:{linkToken}";
}

internal sealed class FakeUsers : IUserRepository
{
    private readonly List<User> _users = [];

    public Task<User?> FindByEmailAsync(string email, CancellationToken ct) =>
        Task.FromResult(_users.SingleOrDefault(user => user.Email == email));

    public Task<bool> TryAddAsync(User user, CancellationToken ct)
    {
        if (_users.Any(other => other.Email == user.Email)) return Task.FromResult(false);
        _users.Add(user);
        return Task.FromResult(true);
    }
}

internal sealed class FakeStorage : IFileStorage
{
    public Dictionary<string, byte[]> Contents { get; } = [];
    public string? FailOnDelete { get; set; }

    public async Task SaveAsync(string key, Stream content, CancellationToken ct)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, ct);
        Contents[key] = copy.ToArray();
    }

    public Task<Stream> OpenAsync(string key, CancellationToken ct) =>
        Task.FromResult<Stream>(new MemoryStream(Contents[key]));

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        if (key == FailOnDelete) throw new IOException("Garage ne répond pas");
        Contents.Remove(key);
        return Task.CompletedTask;
    }
}

internal sealed class FakeFiles : IFileRepository, IFileReader
{
    public List<SharedFile> Files { get; } = [];
    public bool FailOnAdd { get; set; }

    public Task AddAsync(SharedFile file, CancellationToken ct)
    {
        if (FailOnAdd) throw new IOException("La base ne répond pas");
        Files.Add(file);
        return Task.CompletedTask;
    }

    public Task<SharedFile?> FindOwnedAsync(Guid fileId, Guid ownerId, CancellationToken ct) =>
        Task.FromResult(Files.SingleOrDefault(file => file.Id == fileId && file.OwnerId == ownerId));

    public Task<IReadOnlyList<SharedFile>> ListExpiredAsync(DateTimeOffset now, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SharedFile>>([.. Files.Where(file => file.IsExpired(now))]);

    public Task RemoveAsync(SharedFile file, CancellationToken ct)
    {
        Files.Remove(file);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<FileDetails>> ListOwnedAsync(
        Guid ownerId, FileStatusFilter status, string? tag, DateTimeOffset now, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<FileDetails>>([
            .. Files
                .Where(file => file.OwnerId == ownerId)
                .Where(file => status == FileStatusFilter.All
                    || file.IsExpired(now) == (status == FileStatusFilter.Expired))
                .Where(file => tag is null || file.Tags.Any(t => t.Label == tag))
                .Select(file => new FileDetails(
                    file.Id, file.Name, file.MimeType, file.Size, file.CreatedAt, file.ExpiresAt,
                    file.IsExpired(now), file.IsPasswordProtected,
                    [.. file.Tags.Select(t => t.Label)], file.LinkToken)),
        ]);

    public Task<LinkTarget?> FindLinkAsync(string linkToken, CancellationToken ct) =>
        Task.FromResult(Files
            .Where(file => file.LinkToken == linkToken)
            .Select(file => new LinkTarget(
                file.Name, file.MimeType, file.Size, file.ExpiresAt, file.PasswordHash, file.StorageKey))
            .SingleOrDefault());
}
