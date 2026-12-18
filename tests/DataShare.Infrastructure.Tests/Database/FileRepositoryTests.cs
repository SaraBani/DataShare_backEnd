using DataShare.Domain.Users;
using DataShare.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DataShare.Infrastructure.Tests.Database;

[Collection(PostgresCollection.Name)]
public sealed class FileRepositoryTests(PostgresFixture postgres)
{
    private async Task<User> SavedUser()
    {
        var user = TestData.NewUser();
        await using var db = postgres.NewContext();
        await new UserRepository(db).TryAddAsync(user, default);
        return user;
    }

    private async Task Save(Domain.Files.SharedFile file)
    {
        await using var db = postgres.NewContext();
        await new FileRepository(db).AddAsync(file, default);
    }

    [Fact]
    public async Task Un_fichier_est_enregistre_avec_ses_tags()
    {
        var lea = await SavedUser();
        var file = TestData.NewFile(lea.Id, tags: ["client", "facture"]);
        await Save(file);

        await using var db = postgres.NewContext();
        var found = await new FileRepository(db).FindOwnedAsync(file.Id, lea.Id, default);

        Assert.NotNull(found);
        Assert.Equal(file.StorageKey, found.StorageKey);
        Assert.Equal(["client", "facture"], found.Tags.Select(tag => tag.Label).Order());
    }

    [Fact]
    public async Task On_ne_trouve_pas_le_fichier_d_un_autre()
    {
        var lea = await SavedUser();
        var tom = await SavedUser();
        var file = TestData.NewFile(lea.Id);
        await Save(file);

        await using var db = postgres.NewContext();
        Assert.Null(await new FileRepository(db).FindOwnedAsync(file.Id, tom.Id, default));
    }

    [Fact]
    public async Task Seuls_les_fichiers_expires_sont_listes()
    {
        var lea = await SavedUser();
        var expired = TestData.NewFile(lea.Id, createdAt: TestData.Now.AddDays(-10), days: 1);
        var valid = TestData.NewFile(lea.Id);
        await Save(expired);
        await Save(valid);

        await using var db = postgres.NewContext();
        var ids = (await new FileRepository(db).ListExpiredAsync(TestData.Now, default)).Select(f => f.Id).ToList();

        Assert.Contains(expired.Id, ids);
        Assert.DoesNotContain(valid.Id, ids);
    }

    [Fact]
    public async Task Supprimer_efface_le_fichier_et_ses_tags()
    {
        var lea = await SavedUser();
        var file = TestData.NewFile(lea.Id, tags: ["client"]);
        await Save(file);

        await using (var db = postgres.NewContext())
        {
            var repository = new FileRepository(db);
            await repository.RemoveAsync((await repository.FindOwnedAsync(file.Id, lea.Id, default))!, default);
        }

        await using var check = postgres.NewContext();
        Assert.False(await check.Files.AnyAsync(f => f.Id == file.Id));
        Assert.Equal(0, await check.Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM file_tags WHERE file_id = {file.Id}").SingleAsync());
    }

    [Fact]
    public async Task Supprimer_un_fichier_deja_supprime_ne_plante_pas()
    {
        var lea = await SavedUser();
        var file = TestData.NewFile(lea.Id);
        await Save(file);

        await using var first = postgres.NewContext();
        await using var second = postgres.NewContext();
        var copy1 = await new FileRepository(first).FindOwnedAsync(file.Id, lea.Id, default);
        var copy2 = await new FileRepository(second).FindOwnedAsync(file.Id, lea.Id, default);

        await new FileRepository(first).RemoveAsync(copy1!, default);
        await new FileRepository(second).RemoveAsync(copy2!, default); // déjà supprimé : pas d'erreur
    }
}
