using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace DataShare.Api.Tests;

/// <summary>Étape 2 : inscription (US03) et connexion (US04).</summary>
[Collection(ApiCollection.Name)]
public sealed class AuthTests(ApiFactory api)
{
    private readonly HttpClient _client = api.NewClient();

    // ---------- Inscription ----------

    [Fact]
    public async Task L_inscription_cree_le_compte_sans_renvoyer_le_mot_de_passe()
    {
        var email = Accounts.NewEmail();

        var response = await _client.RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(["id", "email", "createdAt"], body.EnumerateObject().Select(field => field.Name));
        Assert.Equal(email, body.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Un_email_deja_utilise_est_refuse_meme_en_majuscules()
    {
        var email = Accounts.NewEmail();
        await _client.RegisterAsync(email);

        var response = await _client.RegisterAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.Equal("EMAIL_ALREADY_USED", error?.Code);
    }

    [Fact]
    public async Task Des_champs_invalides_sont_signales_un_par_un()
    {
        var response = await _client.RegisterAsync("pas-un-email", password: "");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.Equal("VALIDATION_ERROR", error?.Code);
        Assert.Equal(["email", "password"], error?.Details?.Select(detail => detail.Field).Order());
    }

    [Theory]
    [InlineData(7)]
    [InlineData(129)]
    public async Task Le_mot_de_passe_doit_contenir_entre_8_et_128_caracteres(int length)
    {
        var response = await _client.RegisterAsync(Accounts.NewEmail(), new string('a', length));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.Equal("password", Assert.Single(error!.Details!).Field);
    }

    // ---------- Connexion ----------

    [Fact]
    public async Task La_connexion_donne_un_token_qui_ouvre_les_routes_privees()
    {
        var email = Accounts.NewEmail();
        await _client.RegisterAsync(email);

        var response = await _client.LoginAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.Equal(3600, login?.ExpiresIn);
        Assert.Equal(email, login?.User.Email);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login?.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/v1/files")).StatusCode);
    }

    [Fact]
    public async Task Un_mauvais_mot_de_passe_et_un_email_inconnu_donnent_la_meme_erreur()
    {
        // Le même message dans les deux cas : on ne révèle pas si un compte existe.
        var email = Accounts.NewEmail();
        await _client.RegisterAsync(email);

        var wrongPassword = await _client.LoginAsync(email, "mauvais-mot-de-passe");
        var unknownEmail = await _client.LoginAsync(Accounts.NewEmail());

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        var expected = new ApiError(401, "INVALID_CREDENTIALS", "Email ou mot de passe incorrect.", null);
        Assert.Equal(expected, await wrongPassword.Content.ReadFromJsonAsync<ApiError>());
        Assert.Equal(expected, await unknownEmail.Content.ReadFromJsonAsync<ApiError>());
    }

    [Fact]
    public async Task Un_token_falsifie_est_refuse()
    {
        var login = await _client.SignUpAndLogInAsync();
        var forged = login.AccessToken[..^4] + "AAAA"; // signature modifiée
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", forged);

        var response = await _client.GetAsync("/api/v1/files");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
