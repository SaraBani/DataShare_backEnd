using DataShare.Application.DTOs;
using DataShare.Infrastructure.Database;
using Xunit;

namespace DataShare.Infrastructure.Tests.Database;

[Collection(PostgresCollection.Name)]
public sealed class FileReaderTests(PostgresFixture postgres)
{
    private async Task<(Guid Owner, Domain.Files.SharedFile Valid, Domain.Files.SharedFile Expired)> Seed()
    {
        var lea = TestData.NewUser();
        var valid = TestData.NewFile(lea.Id, tags: ["client"], passwordHash: "hash");
        var expired = TestData.NewFile(lea.Id, createdAt: TestData.Now.AddDays(-10), days: 1, tags: ["perso"]);

        await using var db = postgres.NewContext();
        await new UserRepository(db).TryAddAsync(lea, default);
        await new FileRepository(db).AddAsync(valid, default);
        await new FileRepository(db).AddAsync(expired, default);
        return (lea.Id, valid, expired);
    }

    private async Task<IReadOnlyList<FileDetails>> List(Guid owner, FileStatusFilter status, string? tag = null)
    {
        await using var db = postgres.NewContext();
        return await new FileReader(db).ListOwnedAsync(owner, status, tag, TestData.Now, default);
    }

    [Fact]
    public async Task Le_filtre_de_statut_separe_valides_et_expires()
    {
        var (owner, valid, expired) = await Seed();

        Assert.Equal([valid.Id], (await List(owner, FileStatusFilter.Valid)).Select(f => f.Id));
        Assert.Equal([expired.Id], (await List(owner, FileStatusFilter.Expired)).Select(f => f.Id));
        // du plus récent au plus ancien
        Assert.Equal([valid.Id, expired.Id], (await List(owner, FileStatusFilter.All)).Select(f => f.Id));
    }

    [Fact]
    public async Task Le_filtre_par_tag_garde_seulement_les_fichiers_du_tag()
    {
        var (owner, valid, _) = await Seed();

        var files = await List(owner, FileStatusFilter.All, "client");

        Assert.Equal([valid.Id], files.Select(f => f.Id));
        Assert.Equal(["client"], files[0].Tags);
        Assert.True(files[0].PasswordProtected);
        Assert.False(files[0].IsExpired);
    }

    [Fact]
    public async Task Un_lien_est_retrouve_par_son_token()
    {
        var (_, valid, _) = await Seed();

        await using var db = postgres.NewContext();
        var link = await new FileReader(db).FindLinkAsync(valid.LinkToken, default);

        Assert.NotNull(link);
        Assert.Equal(valid.StorageKey, link.StorageKey);
        Assert.Equal("hash", link.PasswordHash);
    }

    [Fact]
    public async Task Un_token_inconnu_renvoie_null()
    {
        await using var db = postgres.NewContext();
        Assert.Null(await new FileReader(db).FindLinkAsync("inconnu", default));
    }
}
