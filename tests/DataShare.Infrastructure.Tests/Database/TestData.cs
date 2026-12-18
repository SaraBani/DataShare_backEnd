using DataShare.Domain.Files;
using DataShare.Domain.Users;

namespace DataShare.Infrastructure.Tests.Database;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Un email différent à chaque test : les tests ne se gênent pas entre eux.</summary>
    public static User NewUser() => User.Create($"{Guid.NewGuid():N}@mail.fr", "hash", Now);

    public static SharedFile NewFile(
        Guid ownerId, DateTimeOffset? createdAt = null, int days = 7, string[]? tags = null, string? passwordHash = null) =>
        SharedFile.Create(ownerId, Guid.NewGuid().ToString("N"), "note.txt", "text/plain", 7, days,
            passwordHash, tags ?? [], createdAt ?? Now);
}
