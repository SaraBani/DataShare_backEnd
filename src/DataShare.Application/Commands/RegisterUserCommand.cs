namespace DataShare.Application.Commands;

/// <summary>US03 : créer un compte.</summary>
public sealed record RegisterUserCommand(string Email, string Password) : ICommand<UserDetails>;
