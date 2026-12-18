namespace DataShare.Domain.Files;

/// <summary>Un fichier partagé. Son contenu est dans Garage, ses informations sont ici.</summary>
public sealed class SharedFile
{
    private readonly List<FileTag> _tags = [];

    private SharedFile() { } 

    public Guid Id { get; private set; }

    /// <summary>Vide pour un dépôt anonyme (US07, pas encore développée).</summary>
    public Guid? OwnerId { get; private set; }

    /// <summary>Code aléatoire présent dans le lien de partage.</summary>
    public string LinkToken { get; private set; } = null!;

    public string Name { get; private set; } = null!;
    public string MimeType { get; private set; } = null!;
    public long Size { get; private set; }

    /// <summary>Nom du fichier dans Garage. Jamais construit avec le nom d'origine.</summary>
    public string StorageKey { get; private set; } = null!;

    public string? PasswordHash { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public IReadOnlyCollection<FileTag> Tags => _tags;

    public bool IsPasswordProtected => PasswordHash is not null;

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;

    public static SharedFile Create(
        Guid? ownerId,
        string linkToken,
        string name,
        string? mimeType,
        long size,
        int expiresInDays,
        string? passwordHash,
        IEnumerable<string> tags,
        DateTimeOffset now)
    {
        FileRules.CheckSize(size);
        FileRules.CheckDays(expiresInDays);

        var id = Guid.CreateVersion7(now);
        var file = new SharedFile
        {
            Id = id,
            OwnerId = ownerId,
            LinkToken = linkToken,
            Name = FileRules.CleanName(name),
            MimeType = mimeType is { Length: > 0 and <= 255 } ? mimeType : "application/octet-stream",
            Size = size,
            StorageKey = id.ToString("N"),
            PasswordHash = passwordHash,
            CreatedAt = now,
            ExpiresAt = now.AddDays(expiresInDays),
        };
        file._tags.AddRange(FileRules.CleanTags(tags).Select(label => new FileTag(label)));
        return file;
    }
}
