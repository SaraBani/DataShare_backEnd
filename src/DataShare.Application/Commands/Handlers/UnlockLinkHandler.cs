namespace DataShare.Application.Commands.Handlers;

public sealed class UnlockLinkHandler(
    IFileReader reader, IPasswordHasher hasher, IDownloadTickets tickets, TimeProvider clock)
    : ICommandHandler<UnlockLinkCommand, IssuedToken>
{
    public async Task<IssuedToken> HandleAsync(UnlockLinkCommand command, CancellationToken ct)
    {
        var link = (await reader.FindLinkAsync(command.LinkToken, ct)).EnsureUsable(clock.GetUtcNow());

        if (link.PasswordHash is null)
            throw new AppException(AppError.PasswordNotRequired, "Ce fichier n'est pas protégé par mot de passe.");
        if (!hasher.Verify(link.PasswordHash, command.Password))
            throw new AppException(AppError.InvalidFilePassword, "Mot de passe incorrect.");

        return tickets.Issue(command.LinkToken);
    }
}
