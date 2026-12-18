namespace DataShare.Domain.Files;

/// <summary>Les règles des spécifications sur les fichiers, réunies à un seul endroit.</summary>
public static class FileRules
{
    public const long MaxSizeBytes = 1_073_741_824; // 1 Go
    public const int NameMaxLength = 255;
    public const int MinDays = 1;
    public const int MaxDays = 7;
    public const int PasswordMinLength = 6;
    public const int PasswordMaxLength = 128;
    public const int TagMaxLength = 30;

    private static readonly HashSet<string> ForbiddenExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".com", ".msi", ".scr", ".ps1", ".vbs", ".sh",
    };

    /// <summary>Retire un éventuel chemin et les caractères invisibles, puis contrôle le nom.</summary>
    public static string CleanName(string name)
    {
        var lastPart = name.Split('/', '\\')[^1];
        // Windows ignore les points et espaces finaux : « virus.exe. » s'ouvrirait comme « virus.exe ».
        var clean = new string(lastPart.Where(c => !char.IsControl(c)).ToArray()).Trim().TrimEnd('.', ' ');

        if (clean.Length is 0 or > NameMaxLength)
            throw new DomainException(DomainError.InvalidValue, "file",
                $"Le nom du fichier doit contenir entre 1 et {NameMaxLength} caractères.");
        if (ForbiddenExtensions.Contains(Path.GetExtension(clean)))
            throw new DomainException(DomainError.FileTypeForbidden, "file", "Ce type de fichier n'est pas autorisé.");
        return clean;
    }

    public static void CheckSize(long size)
    {
        if (size > MaxSizeBytes)
            throw new DomainException(DomainError.FileTooLarge, "file", "Le fichier dépasse 1 Go.");
    }

    public static void CheckDays(int days)
    {
        if (days is < MinDays or > MaxDays)
            throw new DomainException(DomainError.InvalidValue, "expiresInDays",
                $"La durée doit être comprise entre {MinDays} et {MaxDays} jours.");
    }

    public static void CheckPassword(string password)
    {
        if (password.Length is < PasswordMinLength or > PasswordMaxLength)
            throw new DomainException(DomainError.InvalidValue, "password",
                $"Le mot de passe doit contenir entre {PasswordMinLength} et {PasswordMaxLength} caractères.");
    }

    public static IReadOnlyList<string> CleanTags(IEnumerable<string> tags)
    {
        var clean = tags.Select(tag => tag.Trim()).ToList();
        if (clean.Any(tag => tag.Length is 0 or > TagMaxLength || tag.Any(char.IsControl)))
            throw new DomainException(DomainError.InvalidValue, "tags",
                $"Un tag doit contenir entre 1 et {TagMaxLength} caractères.");
        if (clean.Distinct().Count() != clean.Count)
            throw new DomainException(DomainError.InvalidValue, "tags", "Un même tag ne peut pas être ajouté deux fois.");
        return clean;
    }
}
