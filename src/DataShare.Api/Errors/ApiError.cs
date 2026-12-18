using System.Text.Json.Serialization;

namespace DataShare.Api.Errors;

/// <summary>Le format unique de toutes les erreurs (schéma « Error » de openapi.yaml).</summary>
internal sealed record ApiError(
    int StatusCode,
    string Code,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<FieldError>? Details = null)
{
    public static readonly ApiError Unauthorized = new(401, "UNAUTHORIZED", "Veuillez vous reconnecter.");
    public static readonly ApiError FileTooLarge = new(413, "FILE_TOO_LARGE", "Le fichier dépasse 1 Go.");
    public static readonly ApiError TooManyRequests =
        new(429, "TOO_MANY_REQUESTS", "Trop de tentatives. Réessayez dans une minute.");
    public static readonly ApiError Internal =
        new(500, "INTERNAL_ERROR", "Une erreur est survenue. Réessayez plus tard.");

    public static ApiError Validation(IReadOnlyList<FieldError> details) =>
        new(400, "VALIDATION_ERROR", "Certains champs sont invalides.", details);

    public Task WriteAsync(HttpContext http, CancellationToken ct)
    {
        http.Response.StatusCode = StatusCode;
        return http.Response.WriteAsJsonAsync(this, ct);
    }
}

internal sealed record FieldError(string Field, string Message);
