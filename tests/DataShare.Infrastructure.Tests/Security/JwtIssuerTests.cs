using DataShare.Domain.Users;
using DataShare.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Xunit;

namespace DataShare.Infrastructure.Tests.Security;

public sealed class JwtIssuerTests
{
    private static readonly User Lea = User.Create("lea@mail.fr", "hash", DateTimeOffset.UtcNow);

    private static IConfiguration Config(string secret) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["JWT_SECRET"] = secret })
        .Build();

    private static readonly IConfiguration Good = Config(new string('a', 32));

    private static Task<Microsoft.IdentityModel.Tokens.TokenValidationResult> Validate(string token, IConfiguration config) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, JwtIssuer.Validation(config));

    [Fact]
    public async Task Le_jeton_est_valide_et_contient_l_id_de_l_utilisateur()
    {
        var token = new JwtIssuer(Good, TimeProvider.System).Issue(Lea);

        var result = await Validate(token.Value, Good);

        Assert.True(result.IsValid);
        Assert.Equal(Lea.Id.ToString(), result.Claims["sub"]);
        Assert.Equal(3600, token.ExpiresInSeconds);
    }

    [Fact]
    public async Task Un_jeton_signe_avec_une_autre_cle_est_refuse()
    {
        var token = new JwtIssuer(Config(new string('b', 32)), TimeProvider.System).Issue(Lea);

        Assert.False((await Validate(token.Value, Good)).IsValid);
    }

    [Fact]
    public async Task Un_jeton_expire_est_refuse()
    {
        var twoHoursAgo = new FakeClock(DateTimeOffset.UtcNow.AddHours(-2));
        var token = new JwtIssuer(Good, twoHoursAgo).Issue(Lea);

        Assert.False((await Validate(token.Value, Good)).IsValid);
    }

    [Fact]
    public void Une_cle_de_moins_de_32_caracteres_est_refusee() =>
        Assert.Throws<InvalidOperationException>(() =>
            new JwtIssuer(Config("trop-court"), TimeProvider.System).Issue(Lea));
}
