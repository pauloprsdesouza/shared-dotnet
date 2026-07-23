using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Paulo.Shared.Options;

namespace Paulo.Shared.Storage;

public interface IObjectStorage
{
    Task EnsureBucketAsync(CancellationToken cancellationToken = default);

    Task PutObjectAsync(
        string objectName,
        Stream data,
        long size,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<Stream> GetObjectAsync(string objectName, CancellationToken cancellationToken = default);

    Task RemoveObjectAsync(string objectName, CancellationToken cancellationToken = default);

    Task<string> GetPresignedGetUrlAsync(string objectName, int expirySeconds = 3600, CancellationToken cancellationToken = default);
}

/// <summary>MinIO / S3-compatible object storage client.</summary>
public sealed class MinioObjectStorage : IObjectStorage
{
    private readonly ObjectStorageOptions _options;
    private readonly IMinioClient _client;
    private readonly ILogger<MinioObjectStorage> _logger;
    private readonly SemaphoreSlim _bucketLock = new(1, 1);
    private bool _bucketReady;

    public MinioObjectStorage(IOptions<ObjectStorageOptions> options, ILogger<MinioObjectStorage> logger)
    {
        _options = options.Value;
        _logger = logger;

        var endpoint = _options.Endpoint
            .Replace("https://", "", StringComparison.OrdinalIgnoreCase)
            .Replace("http://", "", StringComparison.OrdinalIgnoreCase)
            .TrimEnd('/');

        _client = new MinioClient()
            .WithEndpoint(endpoint)
            .WithCredentials(_options.AccessKey, _options.SecretKey)
            .WithSSL(_options.UseSsl)
            .Build();
    }

    public async Task EnsureBucketAsync(CancellationToken cancellationToken = default)
    {
        if (_bucketReady)
        {
            return;
        }

        await _bucketLock.WaitAsync(cancellationToken);
        try
        {
            if (_bucketReady)
            {
                return;
            }

            var exists = await _client.BucketExistsAsync(
                new BucketExistsArgs().WithBucket(_options.Bucket),
                cancellationToken);

            if (!exists)
            {
                await _client.MakeBucketAsync(
                    new MakeBucketArgs().WithBucket(_options.Bucket),
                    cancellationToken);
                _logger.LogInformation("Created object storage bucket {Bucket}", _options.Bucket);
            }

            _bucketReady = true;
        }
        finally
        {
            _bucketLock.Release();
        }
    }

    public async Task PutObjectAsync(
        string objectName,
        Stream data,
        long size,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        await EnsureBucketAsync(cancellationToken);
        await _client.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectName)
                .WithStreamData(data)
                .WithObjectSize(size)
                .WithContentType(contentType),
            cancellationToken);
    }

    public async Task<Stream> GetObjectAsync(string objectName, CancellationToken cancellationToken = default)
    {
        await EnsureBucketAsync(cancellationToken);
        var ms = new MemoryStream();
        await _client.GetObjectAsync(
            new GetObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectName)
                .WithCallbackStream(stream => stream.CopyTo(ms)),
            cancellationToken);
        ms.Position = 0;
        return ms;
    }

    public async Task RemoveObjectAsync(string objectName, CancellationToken cancellationToken = default)
    {
        await EnsureBucketAsync(cancellationToken);
        await _client.RemoveObjectAsync(
            new RemoveObjectArgs().WithBucket(_options.Bucket).WithObject(objectName),
            cancellationToken);
    }

    public async Task<string> GetPresignedGetUrlAsync(
        string objectName,
        int expirySeconds = 3600,
        CancellationToken cancellationToken = default)
    {
        await EnsureBucketAsync(cancellationToken);
        return await _client.PresignedGetObjectAsync(
            new PresignedGetObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectName)
                .WithExpiry(expirySeconds));
    }
}
