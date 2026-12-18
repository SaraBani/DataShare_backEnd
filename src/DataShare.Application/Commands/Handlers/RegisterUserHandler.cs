using DataShare.Domain.Users;

namespace DataShare.Application.Commands.Handlers;

public sealed class RegisterUserHandler(IUserRepository users, IPasswordHasher hasher, TimeProvider clock)
    : ICommandHandler<RegisterUserCommand, UserDetails>
{
    public async Task<UserDetails> HandleAsync(RegisterUserCommand command, CancellationToken ct)
    {
        User.CheckPassword(command.Password);
        var user = User.Create(command.Email, hasher.Hash(command.Password), clock.GetUtcNow());

        if (!await users.TryAddAsync(user, ct))
            throw new AppException(AppError.EmailAlreadyUsed, "Un compte existe déjà avec cette adresse email.");

        return UserDetails.From(user);
    }
}
