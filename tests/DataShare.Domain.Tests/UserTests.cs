using DataShare.Domain.Users;
using Xunit;

namespace DataShare.Domain.Tests;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("Lea@Mail.fr", "lea@mail.fr")]
    [InlineData("  lea@mail.fr  ", "lea@mail.fr")]
    public void L_email_est_mis_en_minuscules_sans_espaces(string email, string expected) =>
        Assert.Equal(expected, User.NormalizeEmail(email));

    [Fact]
    public void Un_nouvel_utilisateur_garde_l_email_normalise_et_la_date()
    {
        var user = User.Create(" Lea@Mail.fr ", "hash", Now);

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("lea@mail.fr", user.Email);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal(Now, user.CreatedAt);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(129)]
    public void Un_mot_de_passe_trop_court_ou_trop_long_est_refuse(int length)
    {
        var error = Assert.Throws<DomainException>(() => User.CheckPassword(new string('a', length)));
        Assert.Equal("password", error.Field);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(128)]
    public void Un_mot_de_passe_de_8_a_128_caracteres_est_accepte(int length) =>
        User.CheckPassword(new string('a', length));
}
