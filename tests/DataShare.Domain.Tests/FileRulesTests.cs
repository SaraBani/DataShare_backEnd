using DataShare.Domain;
using DataShare.Domain.Files;
using Xunit;

namespace DataShare.Domain.Tests;

public sealed class FileRulesTests
{
    [Theory]
    [InlineData("virus.exe")]
    [InlineData("VIRUS.EXE")]
    [InlineData("virus.exe. ")]
    [InlineData("photo.jpg.bat")]
    public void Un_fichier_dangereux_est_refuse(string name)
    {
        var error = Assert.Throws<DomainException>(() => FileRules.CleanName(name));
        Assert.Equal(DomainError.FileTypeForbidden, error.Error);
    }

    [Theory]
    [InlineData("devis août.pdf", "devis août.pdf")]
    [InlineData("C:\\Documents\\devis.pdf", "devis.pdf")]
    [InlineData("../../etc/passwd", "passwd")]
    public void Le_chemin_est_retire_du_nom(string name, string expected) =>
        Assert.Equal(expected, FileRules.CleanName(name));

    [Fact]
    public void Un_fichier_de_1_Go_pile_est_accepte() => FileRules.CheckSize(FileRules.MaxSizeBytes);

    [Fact]
    public void Un_fichier_de_plus_de_1_Go_est_refuse()
    {
        var error = Assert.Throws<DomainException>(() => FileRules.CheckSize(FileRules.MaxSizeBytes + 1));
        Assert.Equal(DomainError.FileTooLarge, error.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void La_duree_doit_etre_entre_1_et_7_jours(int days) =>
        Assert.Throws<DomainException>(() => FileRules.CheckDays(days));

    [Fact]
    public void Un_tag_en_double_est_refuse() =>
        Assert.Throws<DomainException>(() => FileRules.CleanTags(["client", " client "]));

    [Fact]
    public void Un_tag_de_plus_de_30_caracteres_est_refuse() =>
        Assert.Throws<DomainException>(() => FileRules.CleanTags([new string('a', 31)]));
}
