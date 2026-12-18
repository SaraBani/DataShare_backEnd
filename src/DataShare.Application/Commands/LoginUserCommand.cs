namespace DataShare.Application.Commands;

/// <summary>US04 : se connecter.</summary>
public sealed record LoginUserCommand(string Email, string Password) : ICommand<LoginResult>;
