using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace DataShare.Api.Tests;

/// <summary>Étape 1 : l'API démarre, répond, et lit la base de test.</summary>
[Collection(ApiCollection.Name)]
public sealed class StartupTests(ApiFactory api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Une_route_privee_refuse_une_demande_sans_token()
    {
        var response = await _client.GetAsync("/api/v1/files");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.Equal(new ApiError(401, "UNAUTHORIZED", "Veuillez vous reconnecter.", null), error);
    }

    [Fact]
    public async Task Un_lien_inconnu_donne_une_erreur_404()
    {
        // Cette réponse vient de la base : elle prouve que l'API est bien branchée sur PostgreSQL.
        var response = await _client.GetAsync("/api/v1/links/lien-inconnu");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.Equal("LINK_NOT_FOUND", error?.Code);
    }
}
