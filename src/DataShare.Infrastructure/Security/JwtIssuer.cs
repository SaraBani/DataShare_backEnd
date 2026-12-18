using System.Text;
using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Domain.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DataShare.Infrastructure.Security;

/// <summary>Fabrique le JWT remis à la connexion, valable 1 heure.</summary>
internal sealed class JwtIssuer(IConfiguration config, TimeProvider clock) : IAccessTokenIssuer
{
    public const string Name = "datashare";
    private const int LifetimeSeconds = 3600;

    public IssuedToken Issue(User user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Name,
            Audience = Name,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddSeconds(LifetimeSeconds),
            Claims = new Dictionary<string, object> { ["sub"] = user.Id.ToString() },
            SigningCredentials = new SigningCredentials(Key(config), SecurityAlgorithms.HmacSha256),
        });
        return new IssuedToken(token, LifetimeSeconds);
    }

    /// <summary>Les contrôles faits sur chaque JWT reçu.</summary>
    public static TokenValidationParameters Validation(IConfiguration config) => new()
    {
        ValidIssuer = Name,
        ValidAudience = Name,
        IssuerSigningKey = Key(config),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.FromSeconds(30),
    };

    private static SymmetricSecurityKey Key(IConfiguration config)
    {
        var bytes = Encoding.UTF8.GetBytes(config.Require("JWT_SECRET"));
        return bytes.Length >= 32
            ? new SymmetricSecurityKey(bytes)
            : throw new InvalidOperationException("JWT_SECRET doit contenir au moins 32 caractères.");
    }
}
