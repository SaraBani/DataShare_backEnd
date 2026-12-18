using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using Microsoft.Extensions.Configuration;

namespace DataShare.Infrastructure.Storage;

/// <summary>Range les fichiers dans Garage. Seule classe du projet qui utilise S3.</summary>
internal sealed class S3FileStorage(IAmazonS3 s3, IConfiguration config) : IFileStorage
{
    private readonly string _bucket = config.Require("S3_BUCKET");

    // TransferUtility découpe tout seul les gros fichiers en morceaux.
    public async Task SaveAsync(string key, Stream content, CancellationToken ct)
    {
        using var transfer = new TransferUtility(s3);
        await transfer.UploadAsync(content, _bucket, key, ct);
    }

    public async Task<Stream> OpenAsync(string key, CancellationToken ct)
    {
        var response = await s3.GetObjectAsync(_bucket, key, ct);
        return response.ResponseStream;
    }

    public Task DeleteAsync(string key, CancellationToken ct) => s3.DeleteObjectAsync(_bucket, key, ct);

    /// <summary>Garage efface seul, après 1 jour, les morceaux laissés par un envoi interrompu.</summary>
    public Task CleanInterruptedUploadsAsync(CancellationToken ct) =>
        s3.PutLifecycleConfigurationAsync(new PutLifecycleConfigurationRequest
        {
            BucketName = _bucket,
            Configuration = new LifecycleConfiguration
            {
                Rules =
                [
                    new LifecycleRule
                    {
                        Id = "envois-interrompus",
                        Status = LifecycleRuleStatus.Enabled,
                        Filter = new LifecycleFilter
                        {
                            LifecycleFilterPredicate = new LifecyclePrefixPredicate { Prefix = "" },
                        },
                        AbortIncompleteMultipartUpload =
                            new LifecycleRuleAbortIncompleteMultipartUpload { DaysAfterInitiation = 1 },
                    },
                ],
            },
        }, ct);
}
