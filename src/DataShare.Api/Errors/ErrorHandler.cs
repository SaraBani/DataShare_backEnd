using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace DataShare.Api.Errors;

/// <summary>Traduit les erreurs de l'application en réponses HTTP.</summary>
internal sealed class ErrorHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var error = exception switch
        {
            AppException app => FromApp(app),
            DomainException domain => FromDomain(domain),
            _ => ApiError.Internal, // le détail va dans les logs, jamais au client
        };
        await error.WriteAsync(http, ct);
        return true;
    }

    private static ApiError FromApp(AppException exception)
    {
        var (status, code) = exception.Error switch
        {
            AppError.EmailAlreadyUsed => (409, "EMAIL_ALREADY_USED"),
            AppError.InvalidCredentials => (401, "INVALID_CREDENTIALS"),
            AppError.FileNotFound => (404, "FILE_NOT_FOUND"),
            AppError.LinkNotFound => (404, "LINK_NOT_FOUND"),
            AppError.LinkExpired => (410, "LINK_EXPIRED"),
            AppError.PasswordNotRequired => (400, "PASSWORD_NOT_REQUIRED"),
            AppError.InvalidFilePassword => (403, "INVALID_FILE_PASSWORD"),
            AppError.DownloadTicketRequired => (403, "DOWNLOAD_TICKET_REQUIRED"),
            _ => throw new ArgumentOutOfRangeException(nameof(exception)),
        };
        return new ApiError(status, code, exception.Message);
    }

    private static ApiError FromDomain(DomainException exception) => exception.Error switch
    {
        DomainError.FileTooLarge => ApiError.FileTooLarge,
        DomainError.FileTypeForbidden => new ApiError(415, "FILE_TYPE_FORBIDDEN", exception.Message),
        _ => ApiError.Validation([new FieldError(exception.Field, exception.Message)]),
    };
}
