using DataShare.Domain.Files;
using Xunit;

namespace DataShare.Domain.Tests;

public sealed class SharedFileTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private static SharedFile NewFile(
        string name = "note.txt", string? mimeType = "text/plain", long size = 7,
        int days = 7, string? passwordHash = null, string[]? tags = null) =>
        SharedFile.Create(Guid.NewGuid(), "token", name, mimeType, size, days, passwordHash, tags ?? [], Now);

    [Fact]
    public void L_expiration_est_calculee_a_partir_de_la_duree()
    {
        var file = NewFile(days: 3);

        Assert.Equal(Now, file.CreatedAt);
        Assert.Equal(Now.AddDays(3), file.ExpiresAt);
    }

    [Fact]
    public void Un_fichier_est_expire_a_partir_de_sa_date_d_expiration()
    {
        var file = NewFile(days: 1);

        Assert.False(file.IsExpired(Now.AddHours(23)));
        Assert.True(file.IsExpired(Now.AddDays(1)));
    }

    [Fact]
    public void Le_nom_dans_Garage_ne_reprend_jamais_le_nom_d_origine()
    {
        var file = NewFile(name: "facture.pdf");

        Assert.Equal(file.Id.ToString("N"), file.StorageKey);
        Assert.DoesNotContain("facture", file.StorageKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Sans_type_le_fichier_est_un_fichier_binaire(string? mimeType) =>
        Assert.Equal("application/octet-stream", NewFile(mimeType: mimeType).MimeType);

    [Fact]
    public void Le_fichier_est_protege_seulement_avec_un_mot_de_passe()
    {
        Assert.False(NewFile().IsPasswordProtected);
        Assert.True(NewFile(passwordHash: "hash").IsPasswordProtected);
    }

    [Fact]
    public void Les_tags_sont_nettoyes()
    {
        var file = NewFile(tags: [" client ", "facture"]);

        Assert.Equal(["client", "facture"], file.Tags.Select(tag => tag.Label));
    }

    [Fact]
    public void Un_fichier_trop_gros_n_est_pas_cree() =>
        Assert.Throws<DomainException>(() => NewFile(size: FileRules.MaxSizeBytes + 1));

    [Fact]
    public void Une_duree_invalide_n_est_pas_creee() =>
        Assert.Throws<DomainException>(() => NewFile(days: 8));
}
