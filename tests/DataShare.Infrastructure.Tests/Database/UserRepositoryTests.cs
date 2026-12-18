using DataShare.Infrastructure.Database;
using Xunit;

namespace DataShare.Infrastructure.Tests.Database;

[Collection(PostgresCollection.Name)]
public sealed class UserRepositoryTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Un_utilisateur_enregistre_est_retrouve_par_son_email()
    {
        var user = TestData.NewUser();
        await using (var db = postgres.NewContext())
            Assert.True(await new UserRepository(db).TryAddAsync(user, default));

        await using var read = postgres.NewContext();
        var found = await new UserRepository(read).FindByEmailAsync(user.Email, default);

        Assert.NotNull(found);
        Assert.Equal(user.Id, found.Id);
        Assert.Equal("hash", found.PasswordHash);
    }

    [Fact]
    public async Task Un_email_deja_utilise_renvoie_false()
    {
        var first = TestData.NewUser();
        var copy = DataShare.Domain.Users.User.Create(first.Email, "autre", TestData.Now);

        await using var db = postgres.NewContext();
        await new UserRepository(db).TryAddAsync(first, default);

        await using var other = postgres.NewContext();
        Assert.False(await new UserRepository(other).TryAddAsync(copy, default));
    }

    [Fact]
    public async Task Un_email_inconnu_renvoie_null()
    {
        await using var db = postgres.NewContext();
        Assert.Null(await new UserRepository(db).FindByEmailAsync("personne@mail.fr", default));
    }
}
