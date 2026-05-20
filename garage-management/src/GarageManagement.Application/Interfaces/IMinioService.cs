namespace GarageManagement.Application.Interfaces;

public interface IMinioService
{
    Task<string> GeneratePresignedPutUrlAsync(string bucket, string objectKey, int expirySeconds = 300);
    Task<string> GeneratePresignedGetUrlAsync(string bucket, string objectKey, int expirySeconds = 3600);
    Task<bool> ObjectExistsAsync(string bucket, string objectKey);
    Task EnsureBucketExistsAsync(string bucket);
}
