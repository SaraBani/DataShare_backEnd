using DataShare.Domain.Users;

namespace DataShare.Application.Services;

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken ct);

    /// <returns>false si l'email est déjà utilisé.</returns>
    Task<bool> TryAddAsync(User user, CancellationToken ct);
}
