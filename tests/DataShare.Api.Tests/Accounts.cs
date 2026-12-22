using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace DataShare.Api.Tests;

public sealed record UserResponse(Guid Id, string Email, DateTimeOffset CreatedAt);

public sealed record LoginResponse(string AccessToken, int ExpiresIn, UserResponse User);

/// <summary>Raccourcis pour les tests qui ont besoin d'un compte.</summary>
public static class Accounts
{
    public const string Password = "motdepasse123";

    /// <summary>Un email différent à chaque appel : les tests ne se gênent pas entre eux.</summary>
    public static string NewEmail() => $"{Guid.NewGuid():N}@mail.fr";

    public static Task<HttpResponseMessage> RegisterAsync(this HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("/api/v1/auth/register", new { email, password });

    public static Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

    /// <summary>Crée un compte, se connecte, et ajoute le token à toutes les demandes du client.</summary>
    public static async Task<LoginResponse> SignUpAndLogInAsync(this HttpClient client)
    {
        var email = NewEmail();
        (await client.RegisterAsync(email)).EnsureSuccessStatusCode();
        var response = await client.LoginAsync(email);
        response.EnsureSuccessStatusCode();
        var login = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return login;
    }
}
