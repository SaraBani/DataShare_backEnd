using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace DataShare.Api.Tests;

public sealed record FileResponse(
    Guid Id,
    string Name,
    string MimeType,
    long Size,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    string Status,
    bool PasswordProtected,
    List<string> Tags,
    string ShareUrl)
{
    /// <summary>Le code du lien, à la fin de l'adresse de partage.</summary>
    public string LinkToken => ShareUrl.Split("/d/")[1];
}

/// <summary>Raccourcis pour envoyer et lister des fichiers.</summary>
public static class Files
{
    public const string Content = "Rapport de test";

    /// <summary>Envoie un fichier comme le front : un formulaire multipart.</summary>
    public static Task<HttpResponseMessage> UploadAsync(
        this HttpClient client,
        string name = "rapport.txt",
        int? days = null,
        string? password = null,
        params string[] tags)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(Content));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(file, "file", name);
        if (days is not null) form.Add(new StringContent(days.ToString()!), "expiresInDays");
        if (password is not null) form.Add(new StringContent(password), "password");
        foreach (var tag in tags) form.Add(new StringContent(tag), "tags");
        return client.PostAsync("/api/v1/files", form);
    }

    /// <summary>Envoie un fichier et renvoie la réponse de l'API, en échouant si l'envoi est refusé.</summary>
    public static async Task<FileResponse> UploadOkAsync(
        this HttpClient client, string name = "rapport.txt", string? password = null, params string[] tags)
    {
        var response = await client.UploadAsync(name, password: password, tags: tags);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<FileResponse>())!;
    }

    public static async Task<List<FileResponse>> ListAsync(this HttpClient client, string query = "")
    {
        var response = await client.GetAsync($"/api/v1/files{query}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<FileResponse>>())!;
    }
}
