using System.Security.Cryptography;
using Amazon.Runtime;
using Amazon.S3;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Xunit;

namespace DataShare.Infrastructure.Tests.Storage;

/// <summary>Un vrai Garage jetable, lancé dans Docker comme dans docker-compose.yml.</summary>
public sealed class GarageFixture : IAsyncLifetime
{
    public const string Bucket = "test-files";

    private readonly string _accessKey = "GK" + RandomNumberGenerator.GetHexString(24, lowercase: true);
    private readonly string _secretKey = RandomNumberGenerator.GetHexString(64, lowercase: true);
    private readonly IContainer _container;

    public GarageFixture() => _container = new ContainerBuilder("dxflrs/garage:v2.6.0")
        .WithCommand("/garage", "server", "--single-node", "--default-bucket")
        .WithEnvironment("GARAGE_RPC_SECRET", RandomNumberGenerator.GetHexString(64, lowercase: true))
        .WithEnvironment("GARAGE_DEFAULT_ACCESS_KEY", _accessKey)
        .WithEnvironment("GARAGE_DEFAULT_SECRET_KEY", _secretKey)
        .WithEnvironment("GARAGE_DEFAULT_BUCKET", Bucket)
        .WithResourceMapping(File.ReadAllBytes(Path.Combine(TestPaths.Root, "garage.toml")), FilePath.Of("/etc/garage.toml"))
        .WithPortBinding(3900, assignRandomHostPort: true)
        .Build();

    public IAmazonS3 S3 { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        S3 = new AmazonS3Client(new BasicAWSCredentials(_accessKey, _secretKey), new AmazonS3Config
        {
            ServiceURL = $"http://{_container.Hostname}:{_container.GetMappedPublicPort(3900)}",
            AuthenticationRegion = "garage",
            ForcePathStyle = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        });

        // Garage crée le bucket juste après son démarrage : on attend qu'il soit prêt.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await S3.ListObjectsV2Async(new() { BucketName = Bucket });
                return;
            }
            catch (Exception) when (attempt < 30)
            {
                await Task.Delay(500);
            }
        }
    }

    public async Task DisposeAsync()
    {
        S3?.Dispose();
        await _container.DisposeAsync();
    }
}
