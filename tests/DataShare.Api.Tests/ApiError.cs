namespace DataShare.Api.Tests;

/// <summary>Le format des erreurs de l'API, lu dans les réponses.</summary>
public sealed record ApiError(int StatusCode, string Code, string Message, List<FieldError>? Details);

public sealed record FieldError(string Field, string Message);
