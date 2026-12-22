using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DataShare.Domain.Files;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DataShare.Api.Tests;

/// <summary>Étape 3 : envoi (US01), liste (US05) et suppression (US06) des fichiers.</summary>
[Collection(ApiCollection.Name)]
public sealed class FilesTests(ApiFactory api)
{
    private readonly HttpClient _client = api.NewClient();

    private async Task<ApiError> ErrorOf(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ApiError>())!;
    }

    // ---------- Envoi ----------

    [Fact]
    public async Task L_envoi_enregistre_le_fichier_et_renvoie_son_lien()
    {
        await _client.SignUpAndLogInAsync();

        var response = await _client.UploadAsync("rapport.txt", days: 3, password: "secret1", tags: ["facture", "projet"]);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var file = (await response.Content.ReadFromJsonAsync<FileResponse>())!;
        Assert.Equal("rapport.txt", file.Name);
        Assert.Equal(Files.Content.Length, file.Size);
        Assert.Equal("valid", file.Status);
        Assert.True(file.PasswordProtected);
        Assert.Equal(["facture", "projet"], file.Tags.Order());
        Assert.Equal(TimeSpan.FromDays(3), file.ExpiresAt - file.CreatedAt);
        Assert.Equal(43, file.LinkToken.Length);

        // Le contenu est dans le stockage, et le mot de passe n'est pas gardé en clair.
        await using var db = api.NewContext();
        var saved = await db.Files.SingleAsync(f => f.Id == file.Id);
        Assert.True(api.Storage.Contains(saved.StorageKey));
        Assert.NotNull(saved.PasswordHash);
        Assert.DoesNotContain("secret1", saved.PasswordHash);
    }

    [Fact]
    public async Task Sans_duree_le_lien_dure_7_jours()
    {
        await _client.SignUpAndLogInAsync();

        var file = await _client.UploadOkAsync();

        Assert.Equal(TimeSpan.FromDays(7), file.ExpiresAt - file.CreatedAt);
        Assert.False(file.PasswordProtected);
    }

    [Fact]
    public async Task Il_faut_etre_connecte_pour_envoyer()
    {
        var response = await _client.UploadAsync();

        Assert.Equal("UNAUTHORIZED", (await ErrorOf(response, HttpStatusCode.Unauthorized)).Code);
    }

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("script.PS1")]
    [InlineData("piege.bat. ")]
    public async Task Un_fichier_executable_est_refuse(string name)
    {
        await _client.SignUpAndLogInAsync();

        var response = await _client.UploadAsync(name);

        Assert.Equal("FILE_TYPE_FORBIDDEN", (await ErrorOf(response, HttpStatusCode.UnsupportedMediaType)).Code);
        Assert.Empty(await _client.ListAsync("?status=all"));
    }

    [Fact]
    public async Task Un_fichier_annonce_a_plus_de_1_Go_est_refuse_sans_etre_recu()
    {
        await _client.SignUpAndLogInAsync();
        var form = new MultipartFormDataContent { { new ByteArrayContent([1, 2, 3]), "file", "gros.zip" } };
        form.Headers.ContentLength = 2L * 1024 * 1024 * 1024; // 2 Go annoncés

        var response = await _client.PostAsync("/api/v1/files", form);

        Assert.Equal("FILE_TOO_LARGE", (await ErrorOf(response, HttpStatusCode.RequestEntityTooLarge)).Code);
    }

    [Theory]
    [InlineData(0, null, new string[0], "expiresInDays")]
    [InlineData(8, null, new string[0], "expiresInDays")]
    [InlineData(null, "court", new string[0], "password")]
    [InlineData(null, null, new[] { "facture", "facture" }, "tags")]
    [InlineData(null, null, new[] { "un-tag-beaucoup-trop-long-pour-l-api" }, "tags")]
    public async Task Une_option_invalide_est_signalee_sur_son_champ(
        int? days, string? password, string[] tags, string field)
    {
        await _client.SignUpAndLogInAsync();

        var response = await _client.UploadAsync(days: days, password: password, tags: tags);

        var error = await ErrorOf(response, HttpStatusCode.BadRequest);
        Assert.Equal(field, Assert.Single(error.Details!).Field);
    }

    [Fact]
    public async Task Un_envoi_sans_fichier_est_refuse()
    {
        await _client.SignUpAndLogInAsync();

        var response = await _client.PostAsync("/api/v1/files", new MultipartFormDataContent { { new StringContent("3"), "expiresInDays" } });

        var error = await ErrorOf(response, HttpStatusCode.BadRequest);
        Assert.Equal("file", Assert.Single(error.Details!).Field);
    }

    // ---------- Liste ----------

    /// <summary>Ajoute directement dans la base un fichier expiré hier.</summary>
    private async Task<SharedFile> AddExpiredFileAsync(Guid ownerId, string name)
    {
        var file = SharedFile.Create(ownerId, Guid.NewGuid().ToString("N"), name, "text/plain", 7, 1, null, [],
            DateTimeOffset.UtcNow.AddDays(-2));
        await using var db = api.NewContext();
        db.Files.Add(file);
        await db.SaveChangesAsync();
        return file;
    }

    [Fact]
    public async Task La_liste_montre_les_fichiers_actifs_du_plus_recent_au_plus_ancien()
    {
        var me = await _client.SignUpAndLogInAsync();
        var first = await _client.UploadOkAsync("premier.txt");
        var second = await _client.UploadOkAsync("second.txt");
        await AddExpiredFileAsync(me.User.Id, "ancien.txt");

        var files = await _client.ListAsync();

        Assert.Equal([second.Id, first.Id], files.Select(file => file.Id));
    }

    [Theory]
    [InlineData("?status=expired", new[] { "ancien.txt" })]
    [InlineData("?status=all", new[] { "actif.txt", "ancien.txt" })]
    public async Task On_filtre_par_statut(string query, string[] expected)
    {
        var me = await _client.SignUpAndLogInAsync();
        await _client.UploadOkAsync("actif.txt");
        var old = await AddExpiredFileAsync(me.User.Id, "ancien.txt");

        var files = await _client.ListAsync(query);

        Assert.Equal(expected, files.Select(file => file.Name).Order());
        Assert.Equal("expired", files.Single(file => file.Id == old.Id).Status);
    }

    [Fact]
    public async Task On_filtre_par_tag()
    {
        await _client.SignUpAndLogInAsync();
        var invoice = await _client.UploadOkAsync("facture.pdf", tags: ["facture", "client"]);
        await _client.UploadOkAsync("photo.png", tags: ["vacances"]);

        var files = await _client.ListAsync("?tag=facture");

        Assert.Equal(invoice.Id, Assert.Single(files).Id);
    }

    [Fact]
    public async Task Un_statut_inconnu_est_refuse()
    {
        await _client.SignUpAndLogInAsync();

        var response = await _client.GetAsync("/api/v1/files?status=tous");

        var error = await ErrorOf(response, HttpStatusCode.BadRequest);
        Assert.Equal("status", Assert.Single(error.Details!).Field);
    }

    [Fact]
    public async Task Chacun_ne_voit_que_ses_fichiers()
    {
        await _client.SignUpAndLogInAsync();
        await _client.UploadOkAsync("a-moi.txt");
        var other = api.NewClient();
        await other.SignUpAndLogInAsync();

        Assert.Empty(await other.ListAsync("?status=all"));
    }

    // ---------- Suppression ----------

    [Fact]
    public async Task La_suppression_efface_le_fichier_et_son_lien()
    {
        await _client.SignUpAndLogInAsync();
        var file = await _client.UploadOkAsync();
        await using var db = api.NewContext();
        var storageKey = (await db.Files.SingleAsync(f => f.Id == file.Id)).StorageKey;

        var response = await _client.DeleteAsync($"/api/v1/files/{file.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await _client.ListAsync("?status=all"));
        Assert.False(api.Storage.Contains(storageKey));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/links/{file.LinkToken}")).StatusCode);
    }

    [Fact]
    public async Task On_ne_peut_pas_supprimer_le_fichier_d_un_autre()
    {
        await _client.SignUpAndLogInAsync();
        var file = await _client.UploadOkAsync();
        var other = api.NewClient();
        await other.SignUpAndLogInAsync();

        var response = await other.DeleteAsync($"/api/v1/files/{file.Id}");

        // La même erreur qu'un fichier inexistant : on ne révèle pas qu'il existe.
        Assert.Equal("FILE_NOT_FOUND", (await ErrorOf(response, HttpStatusCode.NotFound)).Code);
        Assert.Single(await _client.ListAsync());
    }

    [Fact]
    public async Task Supprimer_un_fichier_inexistant_donne_une_erreur_404()
    {
        await _client.SignUpAndLogInAsync();

        var response = await _client.DeleteAsync($"/api/v1/files/{Guid.NewGuid()}");

        Assert.Equal("FILE_NOT_FOUND", (await ErrorOf(response, HttpStatusCode.NotFound)).Code);
    }
}
