using System.Text;
using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Domain;
using Xunit;

namespace DataShare.Application.Tests;

public sealed class FileTests
{
    private static readonly Guid Lea = Guid.NewGuid();
    private static readonly Guid Tom = Guid.NewGuid();

    private readonly FakeFiles _files = new();
    private readonly FakeStorage _storage = new();
    private readonly FakeHasher _hasher = new();
    private readonly FakeTokens _tokens = new();
    private readonly FakeClock _clock = new();

    private Task<FileDetails> Upload(string name = "note.txt", int days = 7, string? password = null) =>
        new UploadFileHandler(_files, _storage, _hasher, _clock).HandleAsync(
            new UploadFileCommand(
                Lea, name, "text/plain", 7, new MemoryStream(Encoding.UTF8.GetBytes("bonjour")), days, password, ["client"]),
            default);

    private Task<IReadOnlyList<FileDetails>> List(Guid user, FileStatusFilter status) =>
        new ListMyFilesHandler(_files, _clock).HandleAsync(new ListMyFilesQuery(user, status, null), default);

    private Task Delete(Guid fileId, Guid user) =>
        new DeleteFileHandler(_files, _storage).HandleAsync(new DeleteFileCommand(fileId, user), default);

    private Task<LinkDetails> GetLink(string token) =>
        new GetLinkHandler(_files, _clock).HandleAsync(new GetLinkQuery(token), default);

    private Task<FileContent> Download(string token, string? ticket = null) =>
        new DownloadFileHandler(_files, _storage, _tokens, _clock)
            .HandleAsync(new DownloadFileQuery(token, ticket), default);

    private async Task<string> Unlock(string token, string password) =>
        (await new UnlockLinkHandler(_files, _hasher, _tokens, _clock)
            .HandleAsync(new UnlockLinkCommand(token, password), default)).Value;

    private Task<PurgeResult> Purge() =>
        new PurgeExpiredFilesHandler(_files, _storage, _clock).HandleAsync(new PurgeExpiredFilesCommand(), default);

    [Fact]
    public async Task Un_fichier_depose_peut_etre_telecharge_avec_son_lien()
    {
        var file = await Upload();
        Assert.Equal(43, file.LinkToken.Length);
        Assert.Equal(_clock.Now.AddDays(7), file.ExpiresAt);

        var download = await Download(file.LinkToken);
        Assert.Equal("bonjour", await new StreamReader(download.Content).ReadToEndAsync());
    }

    [Fact]
    public async Task Un_fichier_interdit_n_est_jamais_envoye_a_Garage()
    {
        await Assert.ThrowsAsync<DomainException>(() => Upload("virus.exe"));
        Assert.Empty(_storage.Contents);
    }

    [Fact]
    public async Task Si_la_base_echoue_le_contenu_est_efface_de_Garage()
    {
        _files.FailOnAdd = true;
        await Assert.ThrowsAsync<IOException>(() => Upload());
        Assert.Empty(_storage.Contents);
    }

    [Fact]
    public async Task Un_fichier_protege_demande_le_bon_mot_de_passe()
    {
        var file = await Upload(password: "secret1");
        Assert.True((await GetLink(file.LinkToken)).PasswordProtected);

        var noTicket = await Assert.ThrowsAsync<AppException>(() => Download(file.LinkToken));
        Assert.Equal(AppError.DownloadTicketRequired, noTicket.Error);

        var wrong = await Assert.ThrowsAsync<AppException>(() => Unlock(file.LinkToken, "mauvais"));
        Assert.Equal(AppError.InvalidFilePassword, wrong.Error);

        var ticket = await Unlock(file.LinkToken, "secret1");
        Assert.Equal("note.txt", (await Download(file.LinkToken, ticket)).Name);
    }

    [Fact]
    public async Task Le_ticket_d_un_fichier_ne_marche_pas_pour_un_autre()
    {
        var first = await Upload(password: "secret1");
        var second = await Upload(password: "secret2");
        var ticket = await Unlock(first.LinkToken, "secret1");
        await Assert.ThrowsAsync<AppException>(() => Download(second.LinkToken, ticket));
    }

    [Fact]
    public async Task Un_mot_de_passe_de_fichier_trop_court_est_refuse() =>
        await Assert.ThrowsAsync<DomainException>(() => Upload(password: "12345"));

    [Fact]
    public async Task Un_lien_expire_ou_inconnu_donne_une_erreur_claire()
    {
        var file = await Upload(days: 1);
        _clock.Now = file.ExpiresAt;

        var expired = await Assert.ThrowsAsync<AppException>(() => Download(file.LinkToken));
        Assert.Equal(AppError.LinkExpired, expired.Error);

        var unknown = await Assert.ThrowsAsync<AppException>(() => GetLink("inconnu"));
        Assert.Equal(AppError.LinkNotFound, unknown.Error);
    }

    [Fact]
    public async Task Chacun_ne_voit_et_ne_supprime_que_ses_fichiers()
    {
        var file = await Upload();
        Assert.Empty(await List(Tom, FileStatusFilter.All));

        var error = await Assert.ThrowsAsync<AppException>(() => Delete(file.Id, Tom));
        Assert.Equal(AppError.FileNotFound, error.Error);
        Assert.Single(_files.Files);
    }

    [Fact]
    public async Task Supprimer_efface_le_contenu_et_les_informations()
    {
        var file = await Upload();
        await Delete(file.Id, Lea);
        Assert.Empty(_storage.Contents);
        Assert.Empty(_files.Files);
    }

    [Fact]
    public async Task La_purge_efface_seulement_les_fichiers_expires()
    {
        await Upload("court.txt", days: 1);
        await Upload("long.txt", days: 7);
        _clock.Now = _clock.Now.AddDays(2);

        Assert.Equal("court.txt", Assert.Single(await List(Lea, FileStatusFilter.Expired)).Name);
        Assert.Equal(1, (await Purge()).Deleted);
        Assert.Equal("long.txt", Assert.Single(await List(Lea, FileStatusFilter.All)).Name);
        Assert.Single(_storage.Contents);
    }

    [Fact]
    public async Task Un_echec_de_purge_n_arrete_pas_les_autres()
    {
        await Upload("a.txt", days: 1);
        await Upload("b.txt", days: 1);
        _clock.Now = _clock.Now.AddDays(2);
        _storage.FailOnDelete = _files.Files[0].StorageKey;

        var result = await Purge();
        Assert.Equal(1, result.Deleted);
        Assert.Single(result.Failures);
        Assert.Single(_files.Files); // sera réessayé demain
    }
}
