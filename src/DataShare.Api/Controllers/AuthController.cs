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
using DataShare.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DataShare.Api.Controllers;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "L'email est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'email n'est pas valide.")]
    [MaxLength(User.EmailMaxLength, ErrorMessage = "L'email est trop long.")]
    public string Email { get; init; } = "";

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    public string Password { get; init; } = "";
}

public sealed class LoginRequest
{
    [Required(ErrorMessage = "L'email est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'email n'est pas valide.")]
    public string Email { get; init; } = "";

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [MaxLength(User.PasswordMaxLength, ErrorMessage = "Le mot de passe est trop long.")]
    public string Password { get; init; } = "";
}

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitSetup.Sensitive)]
public sealed class AuthController : ControllerBase
{
    /// <summary>US03 : créer un compte.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<UserDetails>> Register(
        RegisterRequest request,
        [FromServices] ICommandHandler<RegisterUserCommand, UserDetails> handler,
        CancellationToken ct)
    {
        var user = await handler.HandleAsync(new RegisterUserCommand(request.Email, request.Password), ct);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    /// <summary>US04 : se connecter.</summary>
    [HttpPost("login")]
    public async Task<LoginResult> Login(
        LoginRequest request,
        [FromServices] ICommandHandler<LoginUserCommand, LoginResult> handler,
        CancellationToken ct) =>
        await handler.HandleAsync(new LoginUserCommand(request.Email, request.Password), ct);
}
