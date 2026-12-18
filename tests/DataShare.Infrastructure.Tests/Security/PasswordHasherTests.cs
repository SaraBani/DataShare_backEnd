using DataShare.Infrastructure.Security;
using Xunit;

namespace DataShare.Infrastructure.Tests.Security;

public sealed class PasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();

    [Fact]
    public void Le_bon_mot_de_passe_est_accepte_et_le_mauvais_refuse()
    {
        var hash = _hasher.Hash("motdepasse");

        Assert.True(_hasher.Verify(hash, "motdepasse"));
        Assert.False(_hasher.Verify(hash, "autre"));
    }

    [Fact]
    public void Le_hash_ne_contient_pas_le_mot_de_passe() =>
        Assert.DoesNotContain("motdepasse", _hasher.Hash("motdepasse"));

    [Fact]
    public void Deux_hash_du_meme_mot_de_passe_sont_differents() =>
        // un sel aléatoire différent à chaque fois
        Assert.NotEqual(_hasher.Hash("motdepasse"), _hasher.Hash("motdepasse"));
}
