using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DataShare.Domain.Files;
using Xunit;

namespace DataShare.Api.Tests;

public sealed record TicketResponse(string Ticket, int ExpiresIn);

/// <summary>Étape 4 : les liens de partage, ouverts sans compte (US02 et US09).</summary>
[Collection(ApiCollection.Name)]
public sealed class LinksTests(ApiFactory api)
{
    /// <summary>Celui qui envoie les fichiers : il a un compte.</summary>
    private readonly HttpClient _owner = api.NewClient();

    /// <summary>Celui qui reçoit le lien : il n'a pas de compte.</summary>
    private readonly HttpClient _visitor = api.NewClient();

    private static string Link(string token, string path = "") => $"/api/v1/links/{token}{path}";

    private async Task<FileResponse> ShareAsync(string name = "rapport.txt", string? password = null)
    {
        await _owner.SignUpAndLogInAsync();
        return await _owner.UploadOkAsync(name, password);
    }

    private Task<HttpResponseMessage> UnlockAsync(string token, string password) =>
        _visitor.PostAsJsonAsync(Link(token, "/access"), new { password });

    private async Task<string> CodeOf(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ApiError>())!.Code;
    }

    /// <summary>Ajoute directement dans la base un fichier expiré hier, et renvoie le code de son lien.</summary>
    private async Task<string> AddExpiredLinkAsync(string? passwordHash = null)
    {
        var owner = await _owner.SignUpAndLogInAsync();
        var token = Guid.NewGuid().ToString("N");
        var file = SharedFile.Create(owner.User.Id, token, "ancien.txt", "text/plain", 7, 1, passwordHash, [],
            DateTimeOffset.UtcNow.AddDays(-2));
        await using var db = api.NewContext();
        db.Files.Add(file);
        await db.SaveChangesAsync();
        return token;
    }

    // ---------- Informations du lien ----------

    [Fact]
    public async Task Le_lien_montre_les_informations_utiles_et_rien_d_autre()
    {
        var file = await ShareAsync(password: "secret1");

        var response = await _visitor.GetAsync(Link(file.LinkToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        // Ni la clé de stockage, ni le mot de passe haché, ni le propriétaire.
        Assert.Equal(
            ["name", "mimeType", "size", "expiresAt", "passwordProtected"],
            body.EnumerateObject().Select(field => field.Name));
        Assert.Equal("rapport.txt", body.GetProperty("name").GetString());
        Assert.True(body.GetProperty("passwordProtected").GetBoolean());
    }

    [Fact]
    public async Task Un_lien_expire_donne_une_erreur_410()
    {
        var token = await AddExpiredLinkAsync();

        Assert.Equal("LINK_EXPIRED", await CodeOf(await _visitor.GetAsync(Link(token)), HttpStatusCode.Gone));
        Assert.Equal("LINK_EXPIRED", await CodeOf(await _visitor.GetAsync(Link(token, "/content")), HttpStatusCode.Gone));
    }

    // ---------- Téléchargement sans mot de passe ----------

    [Fact]
    public async Task Le_fichier_se_telecharge_sans_compte()
    {
        var file = await ShareAsync("rapport-été.txt");

        var response = await _visitor.GetAsync(Link(file.LinkToken, "/content"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Files.Content, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Le_fichier_est_toujours_enregistre_jamais_ouvert_dans_la_page()
    {
        var file = await ShareAsync("rapport-été.txt");

        var response = await _visitor.GetAsync(Link(file.LinkToken, "/content"));

        var headers = response.Content.Headers;
        Assert.Equal("application/octet-stream", headers.ContentType?.MediaType);
        Assert.Equal("attachment", headers.ContentDisposition?.DispositionType);
        Assert.Equal("rapport-été.txt", headers.ContentDisposition?.FileNameStar);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Un_fichier_sans_mot_de_passe_n_accepte_pas_de_mot_de_passe()
    {
        var file = await ShareAsync();

        var response = await UnlockAsync(file.LinkToken, "secret1");

        Assert.Equal("PASSWORD_NOT_REQUIRED", await CodeOf(response, HttpStatusCode.BadRequest));
    }

    // ---------- Téléchargement avec mot de passe ----------

    [Fact]
    public async Task Le_bon_mot_de_passe_donne_un_ticket_qui_permet_de_telecharger()
    {
        var file = await ShareAsync(password: "secret1");

        var unlock = await UnlockAsync(file.LinkToken, "secret1");

        Assert.Equal(HttpStatusCode.OK, unlock.StatusCode);
        var ticket = (await unlock.Content.ReadFromJsonAsync<TicketResponse>())!;
        Assert.Equal(300, ticket.ExpiresIn); // 5 minutes

        var download = await _visitor.GetAsync(Link(file.LinkToken, $"/content?ticket={Uri.EscapeDataString(ticket.Ticket)}"));
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(Files.Content, await download.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_fichier_protege_ne_se_telecharge_pas_sans_ticket()
    {
        var file = await ShareAsync(password: "secret1");

        var noTicket = await _visitor.GetAsync(Link(file.LinkToken, "/content"));
        var fakeTicket = await _visitor.GetAsync(Link(file.LinkToken, "/content?ticket=faux"));

        Assert.Equal("DOWNLOAD_TICKET_REQUIRED", await CodeOf(noTicket, HttpStatusCode.Forbidden));
        Assert.Equal("DOWNLOAD_TICKET_REQUIRED", await CodeOf(fakeTicket, HttpStatusCode.Forbidden));
    }

    [Fact]
    public async Task Le_ticket_d_un_fichier_n_ouvre_pas_un_autre_fichier()
    {
        var first = await ShareAsync(password: "secret1");
        var second = await _owner.UploadOkAsync("autre.txt", "secret1");
        var unlock = await UnlockAsync(first.LinkToken, "secret1");
        var ticket = (await unlock.Content.ReadFromJsonAsync<TicketResponse>())!.Ticket;

        var response = await _visitor.GetAsync(Link(second.LinkToken, $"/content?ticket={Uri.EscapeDataString(ticket)}"));

        Assert.Equal("DOWNLOAD_TICKET_REQUIRED", await CodeOf(response, HttpStatusCode.Forbidden));
    }

    [Fact]
    public async Task Un_mauvais_mot_de_passe_est_refuse()
    {
        var file = await ShareAsync(password: "secret1");

        var response = await UnlockAsync(file.LinkToken, "mauvais");

        Assert.Equal("INVALID_FILE_PASSWORD", await CodeOf(response, HttpStatusCode.Forbidden));
    }

    [Fact]
    public async Task Un_mot_de_passe_vide_est_signale_sur_son_champ()
    {
        var file = await ShareAsync(password: "secret1");

        var response = await UnlockAsync(file.LinkToken, "");

        Assert.Equal("VALIDATION_ERROR", await CodeOf(response, HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task On_ne_peut_pas_debloquer_un_lien_expire()
    {
        var token = await AddExpiredLinkAsync(passwordHash: "hash");

        Assert.Equal("LINK_EXPIRED", await CodeOf(await UnlockAsync(token, "secret1"), HttpStatusCode.Gone));
    }
}
