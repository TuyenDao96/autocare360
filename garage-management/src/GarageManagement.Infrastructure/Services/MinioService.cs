using GarageManagement.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Minio;
using Minio.DataModel.Args;

namespace GarageManagement.Infrastructure.Services;

public class MinioService : IMinioService
{
    private readonly IMinioClient _minioClient;

    public MinioService(IMinioClient minioClient)
    {
        _minioClient = minioClient;
    }

    public async Task<string> GeneratePresignedPutUrlAsync(string bucket, string objectKey, int expirySeconds = 300)
    {
        await EnsureBucketExistsAsync(bucket);
        var args = new PresignedPutObjectArgs()
            .WithBucket(bucket)
            .WithObject(objectKey)
            .WithExpiry(expirySeconds);
        return await _minioClient.PresignedPutObjectAsync(args);
    }

    public async Task<string> GeneratePresignedGetUrlAsync(string bucket, string objectKey, int expirySeconds = 3600)
    {
        var args = new PresignedGetObjectArgs()
            .WithBucket(bucket)
            .WithObject(objectKey)
            .WithExpiry(expirySeconds);
        return await _minioClient.PresignedGetObjectAsync(args);
    }

    public async Task<bool> ObjectExistsAsync(string bucket, string objectKey)
    {
        try
        {
            var args = new StatObjectArgs()
                .WithBucket(bucket)
                .WithObject(objectKey);
            await _minioClient.StatObjectAsync(args);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task EnsureBucketExistsAsync(string bucket)
    {
        var args = new BucketExistsArgs().WithBucket(bucket);
        bool exists = await _minioClient.BucketExistsAsync(args);
        if (!exists)
        {
            var makeArgs = new MakeBucketArgs().WithBucket(bucket);
            await _minioClient.MakeBucketAsync(makeArgs);
        }
    }
}
