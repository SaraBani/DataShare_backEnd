using DataShare.Domain.Users;

namespace DataShare.Application.DTOs;

/// <summary>Ce que l'on montre d'un utilisateur. Jamais le mot de passe.</summary>
public sealed record UserDetails(Guid Id, string Email, DateTimeOffset CreatedAt)
{
    public static UserDetails From(User user) => new(user.Id, user.Email, user.CreatedAt);
}
