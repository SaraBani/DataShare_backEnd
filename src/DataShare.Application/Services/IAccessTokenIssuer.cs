using DataShare.Domain.Users;

namespace DataShare.Application.Services;

/// <summary>Crée le JWT, la « carte d'accès » d'un utilisateur connecté.</summary>
public interface IAccessTokenIssuer
{
    IssuedToken Issue(User user);
}
