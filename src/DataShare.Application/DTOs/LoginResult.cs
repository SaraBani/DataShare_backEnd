namespace DataShare.Application.DTOs;

public sealed record LoginResult(string AccessToken, int ExpiresIn, UserDetails User);
