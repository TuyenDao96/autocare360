using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Domain.Exceptions;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/photos")]
[Authorize]
public class PhotosController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IMinioService _minioService;

    public PhotosController(AppDbContext db, ITenantContext tenantContext, IMinioService minioService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _minioService = minioService;
    }

    [HttpPost("upload-url")]
    public async Task<IActionResult> GetUploadUrl([FromBody] UploadUrlRequest request)
    {
        if (request.FileSizeBytes > 10 * 1024 * 1024)
            throw new Domain.Exceptions.ValidationException("File size exceeds 10MB limit.");

        var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp" };
        if (!allowedTypes.Contains(request.ContentType.ToLower()))
            throw new Domain.Exceptions.ValidationException("Only JPEG, PNG, and WebP files are allowed.");

        var order = await _db.RepairOrders.FirstOrDefaultAsync(r => r.Id == request.RepairOrderId && r.TenantId == _tenantContext.TenantId);
        if (order == null) throw new NotFoundException("Repair order not found.");

        var bucket = $"tenant-{_tenantContext.TenantId}";
        var ext = request.ContentType switch
        {
            "image/jpeg" => "jpg",
            "image/png" => "png",
            "image/webp" => "webp",
            _ => "jpg"
        };
        var objectKey = $"repair-orders/{request.RepairOrderId}/{Guid.NewGuid()}.{ext}";

        await _minioService.EnsureBucketExistsAsync(bucket);
        var presignedUrl = await _minioService.GeneratePresignedPutUrlAsync(bucket, objectKey);

        return Ok(new { presignedUrl, objectKey, bucket });
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> ConfirmUpload([FromBody] ConfirmUploadRequest request)
    {
        var exists = await _minioService.ObjectExistsAsync(request.Bucket, request.ObjectKey);
        if (!exists)
            throw new NotFoundException("Object not found in storage.");

        var order = await _db.RepairOrders.FirstOrDefaultAsync(r => r.Id == request.RepairOrderId && r.TenantId == _tenantContext.TenantId);
        if (order == null) throw new NotFoundException("Repair order not found.");

        var photo = new Photo
        {
            TenantId = _tenantContext.TenantId,
            RepairOrderId = request.RepairOrderId,
            Bucket = request.Bucket,
            ObjectKey = request.ObjectKey,
            OriginalFilename = request.OriginalFilename,
            Type = request.PhotoType,
            UploadedBy = _tenantContext.UserId,
            UploadedAt = DateTime.UtcNow
        };

        _db.Photos.Add(photo);
        await _db.SaveChangesAsync();

        return Ok(new { photo.Id, photo.ObjectKey, photo.Type, photo.UploadedAt });
    }
}

public record UploadUrlRequest(Guid RepairOrderId, string OriginalFilename, string ContentType, long FileSizeBytes);
public record ConfirmUploadRequest(Guid RepairOrderId, string Bucket, string ObjectKey, string OriginalFilename, PhotoType PhotoType);
