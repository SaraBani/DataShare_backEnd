namespace DataShare.Application.Services;

/// <summary>L'endroit où est rangé le contenu des fichiers (Garage).</summary>
public interface IFileStorage
{
    Task SaveAsync(string key, Stream content, CancellationToken ct);
    Task<Stream> OpenAsync(string key, CancellationToken ct);

    /// <summary>Sans erreur si le fichier n'existe plus : on peut relancer la suppression.</summary>
    Task DeleteAsync(string key, CancellationToken ct);
}
