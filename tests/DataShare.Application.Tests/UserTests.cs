using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Domain;
using Xunit;

namespace DataShare.Application.Tests;

public sealed class UserTests
{
    private readonly FakeUsers _users = new();
    private readonly FakeHasher _hasher = new();

    private Task Register(string email, string password) =>
        new RegisterUserHandler(_users, _hasher, new FakeClock())
            .HandleAsync(new RegisterUserCommand(email, password), default);

    private Task<LoginResult> Login(string email, string password) =>
        new LoginUserHandler(_users, _hasher, new FakeTokens())
            .HandleAsync(new LoginUserCommand(email, password), default);

    [Fact]
    public async Task On_peut_se_connecter_apres_inscription_sans_tenir_compte_des_majuscules()
    {
        await Register("Lea@Example.com", "motdepasse");
        var result = await Login("lea@example.COM", "motdepasse");
        Assert.Equal("lea@example.com", result.User.Email);
        Assert.NotEmpty(result.AccessToken);
    }

    [Fact]
    public async Task Le_mot_de_passe_est_enregistre_hache()
    {
        await Register("lea@example.com", "motdepasse");
        var user = await _users.FindByEmailAsync("lea@example.com", default);
        Assert.NotEqual("motdepasse", user!.PasswordHash);
    }

    [Fact]
    public async Task Un_email_deja_utilise_est_refuse()
    {
        await Register("lea@example.com", "motdepasse");
        var error = await Assert.ThrowsAsync<AppException>(() => Register("LEA@example.com", "autremotdepasse"));
        Assert.Equal(AppError.EmailAlreadyUsed, error.Error);
    }

    [Fact]
    public async Task Un_mot_de_passe_trop_court_est_refuse() =>
        await Assert.ThrowsAsync<DomainException>(() => Register("lea@example.com", "1234567"));

    [Fact]
    public async Task Email_inconnu_et_mauvais_mot_de_passe_donnent_la_meme_erreur()
    {
        await Register("lea@example.com", "motdepasse");
        var wrongPassword = await Assert.ThrowsAsync<AppException>(() => Login("lea@example.com", "incorrect"));
        var unknownEmail = await Assert.ThrowsAsync<AppException>(() => Login("inconnu@example.com", "motdepasse"));
        Assert.Equal(AppError.InvalidCredentials, wrongPassword.Error);
        Assert.Equal(wrongPassword.Message, unknownEmail.Message);
    }
}
