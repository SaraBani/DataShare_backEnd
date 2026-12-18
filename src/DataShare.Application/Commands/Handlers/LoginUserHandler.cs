using DataShare.Domain.Users;

namespace DataShare.Application.Commands.Handlers;

public sealed class LoginUserHandler(IUserRepository users, IPasswordHasher hasher, IAccessTokenIssuer tokens)
    : ICommandHandler<LoginUserCommand, LoginResult>
{
    public async Task<LoginResult> HandleAsync(LoginUserCommand command, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(User.NormalizeEmail(command.Email), ct);

        if (user is null)
        {
            hasher.Hash(command.Password);
            throw InvalidCredentials();
        }

        if (!hasher.Verify(user.PasswordHash, command.Password))
            throw InvalidCredentials();

        var token = tokens.Issue(user);
        return new LoginResult(token.Value, token.ExpiresInSeconds, UserDetails.From(user));
    }

    private static AppException InvalidCredentials() =>
        new(AppError.InvalidCredentials, "Email ou mot de passe incorrect.");
}
