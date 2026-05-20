using GarageManagement.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;

namespace GarageManagement.Infrastructure.Services;

public class OtpService : IOtpService
{
    private readonly IMemoryCache _cache;
    private readonly bool _isDevelopment;

    public OtpService(IMemoryCache cache, bool isDevelopment = false)
    {
        _cache = cache;
        _isDevelopment = isDevelopment;
    }

    public Task<string> GenerateOtpAsync(string phone)
    {
        var otp = _isDevelopment ? "123456" : GenerateRandomOtp();
        var cacheKey = $"otp:{phone}";
        _cache.Set(cacheKey, otp, TimeSpan.FromMinutes(5));
        return Task.FromResult(otp);
    }

    public Task<bool> VerifyOtpAsync(string phone, string otp)
    {
        var cacheKey = $"otp:{phone}";
        if (_cache.TryGetValue(cacheKey, out string? storedOtp))
        {
            if (storedOtp == otp)
            {
                _cache.Remove(cacheKey);
                return Task.FromResult(true);
            }
        }
        return Task.FromResult(false);
    }

    private static string GenerateRandomOtp()
    {
        return RandomNumberGenerator.GetInt32(100000, 999999).ToString();
    }
}
