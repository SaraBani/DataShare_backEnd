namespace DataShare.Domain.Users;

public sealed class User
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int EmailMaxLength = 254;

    private User() { } // utilisé par Entity Framework

    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    public static User Create(string email, string passwordHash, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        Email = NormalizeEmail(email),
        PasswordHash = passwordHash,
        CreatedAt = now,
    };

    /// <summary>« Lea@Mail.fr » et « lea@mail.fr » sont le même compte.</summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static void CheckPassword(string password)
    {
        if (password.Length is < PasswordMinLength or > PasswordMaxLength)
            throw new DomainException(DomainError.InvalidValue, "password",
                $"Le mot de passe doit contenir entre {PasswordMinLength} et {PasswordMaxLength} caractères.");
    }
}
