using System.ComponentModel.DataAnnotations;
using DataShare.Api.Setup;
using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Domain.Files;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DataShare.Api.Controllers;

public sealed class UnlockRequest
{
    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [MaxLength(FileRules.PasswordMaxLength, ErrorMessage = "Le mot de passe est trop long.")]
    public string Password { get; init; } = "";
}

public sealed record TicketResponse(string Ticket, int ExpiresIn);

/// <summary>Accessible sans compte : il suffit d'avoir le lien.</summary>
[ApiController]
[Route("api/v1/links/{token}")]
public sealed class LinksController : ControllerBase
{
    /// <summary>US02 : voir les informations du fichier.</summary>
    [HttpGet]
    public Task<LinkDetails> Get(
        string token, [FromServices] IQueryHandler<GetLinkQuery, LinkDetails> handler, CancellationToken ct) =>
        handler.HandleAsync(new GetLinkQuery(token), ct);

    /// <summary>US09 : donner le mot de passe, recevoir un ticket.</summary>
    [HttpPost("access")]
    [EnableRateLimiting(RateLimitSetup.Sensitive)]
    public async Task<TicketResponse> Unlock(
        string token,
        UnlockRequest request,
        [FromServices] ICommandHandler<UnlockLinkCommand, IssuedToken> handler,
        CancellationToken ct)
    {
        var ticket = await handler.HandleAsync(new UnlockLinkCommand(token, request.Password), ct);
        return new TicketResponse(ticket.Value, ticket.ExpiresInSeconds);
    }

    /// <summary>US02 : télécharger le contenu.</summary>
    [HttpGet("content")]
    public async Task<FileStreamResult> Download(
        string token,
        [FromServices] IQueryHandler<DownloadFileQuery, FileContent> handler,
        CancellationToken ct,
        string? ticket = null)
    {
        var file = await handler.HandleAsync(new DownloadFileQuery(token, ticket), ct);

        Response.ContentLength = file.Size;
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "no-store";
        // Donner un nom force l'enregistrement : le fichier n'est jamais ouvert dans la page.
        return File(file.Content, "application/octet-stream", file.Name);
    }
}
