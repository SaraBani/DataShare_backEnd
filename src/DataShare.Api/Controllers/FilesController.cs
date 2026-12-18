using System.ComponentModel.DataAnnotations;
using DataShare.Api.Errors;
using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Domain.Files;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DataShare.Api.Controllers;

public sealed class UploadRequest
{
    [Required(ErrorMessage = "Choisissez un fichier.")]
    public IFormFile? File { get; init; }

    public int ExpiresInDays { get; init; } = FileRules.MaxDays;
    public string? Password { get; init; }
    public List<string>? Tags { get; init; }
}

public sealed record FileResponse(
    Guid Id,
    string Name,
    string MimeType,
    long Size,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    string Status,
    bool PasswordProtected,
    IReadOnlyList<string> Tags,
    string ShareUrl);

[ApiController]
[Authorize]
[Route("api/v1/files")]
public sealed class FilesController(IConfiguration config) : ControllerBase
{
    // Un peu plus de 1 Go : le formulaire ajoute quelques octets autour du fichier.
    private const long MaxRequestBytes = FileRules.MaxSizeBytes + 1_048_576;

    /// <summary>US01 : déposer un fichier.</summary>
    [HttpPost]
    [RejectTooLarge(MaxRequestBytes)]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ActionResult<FileResponse>> Upload(
        [FromForm] UploadRequest request,
        [FromServices] ICommandHandler<UploadFileCommand, FileDetails> handler,
        CancellationToken ct)
    {
        var upload = request.File!;
        await using var content = upload.OpenReadStream();
        var file = await handler.HandleAsync(
            new UploadFileCommand(
                CurrentUserId, upload.FileName, upload.ContentType, upload.Length, content,
                request.ExpiresInDays, request.Password, request.Tags ?? []),
            ct);
        return StatusCode(StatusCodes.Status201Created, ToResponse(file));
    }

    /// <summary>US05 : voir ses fichiers. Par défaut, seulement ceux qui ne sont pas expirés.</summary>
    [HttpGet]
    public async Task<IEnumerable<FileResponse>> List(
        [FromServices] IQueryHandler<ListMyFilesQuery, IReadOnlyList<FileDetails>> handler,
        CancellationToken ct,
        [RegularExpression("valid|expired|all", ErrorMessage = "Valeurs possibles : valid, expired, all.")]
        string status = "valid",
        [MaxLength(FileRules.TagMaxLength, ErrorMessage = "Un tag contient 30 caractères au plus.")]
        string? tag = null)
    {
        var filter = Enum.Parse<FileStatusFilter>(status, ignoreCase: true);
        var files = await handler.HandleAsync(new ListMyFilesQuery(CurrentUserId, filter, tag), ct);
        return files.Select(ToResponse);
    }

    /// <summary>US06 : supprimer un de ses fichiers.</summary>
    [HttpDelete("{fileId}")]
    public async Task<IActionResult> Delete(
        Guid fileId,
        [FromServices] ICommandHandler<DeleteFileCommand, Nothing> handler,
        CancellationToken ct)
    {
        await handler.HandleAsync(new DeleteFileCommand(fileId, CurrentUserId), ct);
        return NoContent();
    }

    /// <summary>Lu dans le JWT, déjà vérifié : l'utilisateur ne peut pas le choisir.</summary>
    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);

    private FileResponse ToResponse(FileDetails file) => new(
        file.Id, file.Name, file.MimeType, file.Size, file.CreatedAt, file.ExpiresAt,
        file.IsExpired ? "expired" : "valid",
        file.PasswordProtected, file.Tags,
        $"{config["APP_URL"]?.TrimEnd('/')}/d/{file.LinkToken}");
}

/// <summary>Refuse tout de suite un envoi annoncé trop gros, sans le recevoir.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class RejectTooLargeAttribute(long maxBytes) : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (context.HttpContext.Request.ContentLength > maxBytes)
            context.Result = new ObjectResult(ApiError.FileTooLarge) { StatusCode = ApiError.FileTooLarge.StatusCode };
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
