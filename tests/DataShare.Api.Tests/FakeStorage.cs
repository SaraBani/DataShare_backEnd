using System.Collections.Concurrent;
using DataShare.Application.Services;

namespace DataShare.Api.Tests;

/// <summary>Garde le contenu des fichiers en mémoire, à la place de Garage.</summary>
public sealed class FakeStorage : IFileStorage
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new();

    public bool Contains(string key) => _files.ContainsKey(key);

    public async Task SaveAsync(string key, Stream content, CancellationToken ct)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, ct);
        _files[key] = copy.ToArray();
    }

    public Task<Stream> OpenAsync(string key, CancellationToken ct) =>
        Task.FromResult<Stream>(new MemoryStream(_files[key]));

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        _files.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}
