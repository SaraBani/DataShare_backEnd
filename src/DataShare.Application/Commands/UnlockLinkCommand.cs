namespace DataShare.Application.Commands;

/// <summary>US09 : échanger le mot de passe du fichier contre un ticket de 5 minutes.</summary>
public sealed record UnlockLinkCommand(string LinkToken, string Password) : ICommand<IssuedToken>;
