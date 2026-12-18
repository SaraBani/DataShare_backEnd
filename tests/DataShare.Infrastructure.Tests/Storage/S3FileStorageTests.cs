using System.Text;
using Amazon.S3;
using DataShare.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DataShare.Infrastructure.Tests.Storage;

public sealed class S3FileStorageTests(GarageFixture garage) : IClassFixture<GarageFixture>
{
    private readonly S3FileStorage _storage = new(garage.S3, new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["S3_BUCKET"] = GarageFixture.Bucket })
        .Build());

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    [Fact]
    public async Task Un_fichier_enregistre_peut_etre_relu()
    {
        var key = Guid.NewGuid().ToString("N");
        await _storage.SaveAsync(key, Content("bonjour"), default);

        await using var stream = await _storage.OpenAsync(key, default);
        using var reader = new StreamReader(stream);

        Assert.Equal("bonjour", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task Un_fichier_supprime_n_existe_plus()
    {
        var key = Guid.NewGuid().ToString("N");
        await _storage.SaveAsync(key, Content("bonjour"), default);

        await _storage.DeleteAsync(key, default);

        var error = await Assert.ThrowsAnyAsync<AmazonS3Exception>(() => _storage.OpenAsync(key, default));
        Assert.Equal(System.Net.HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public Task Supprimer_un_fichier_qui_n_existe_pas_ne_plante_pas() =>
        _storage.DeleteAsync("jamais-envoye", default);

    [Fact]
    public Task La_regle_de_nettoyage_est_acceptee_par_Garage() =>
        _storage.CleanInterruptedUploadsAsync(default);
}
