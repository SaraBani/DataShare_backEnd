namespace DataShare.Application.Exceptions;

/// <summary>Les erreurs prévues. L'API les traduit en codes HTTP.</summary>
public enum AppError
{
    EmailAlreadyUsed,
    InvalidCredentials,
    FileNotFound,
    LinkNotFound,
    LinkExpired,
    PasswordNotRequired,
    InvalidFilePassword,
    DownloadTicketRequired,
}

public sealed class AppException(AppError error, string message) : Exception(message)
{
    public AppError Error { get; } = error;
}
