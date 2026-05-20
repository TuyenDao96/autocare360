using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;
using System.Text.Json;

namespace GarageManagement.Infrastructure.Services;

public class ZaloOaService : IZaloOaService
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    public ZaloOaService(
        AppDbContext db,
        IDataProtectionProvider dataProtectionProvider,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _protector = dataProtectionProvider.CreateProtector("ZaloOaTokens");
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    public Task<string> GetAuthorizationUrlAsync(Guid tenantId, string redirectUri)
    {
        var appId = _configuration["Zalo:AppId"] ?? "";
        var state = tenantId.ToString();
        var url = $"https://oauth.zaloapp.com/v4/oa/permission?app_id={appId}&redirect_uri={Uri.EscapeDataString(redirectUri)}&state={state}";
        return Task.FromResult(url);
    }

    public async Task ExchangeCodeForTokenAsync(Guid tenantId, string code, string redirectUri)
    {
        var appId = _configuration["Zalo:AppId"] ?? "";
        var appSecret = _configuration["Zalo:AppSecret"] ?? "";

        var client = _httpClientFactory.CreateClient();
        var response = await client.PostAsync("https://oauth.zaloapp.com/v4/oa/access_token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["app_id"] = appId,
                ["app_secret"] = appSecret,
                ["code"] = code,
                ["grant_type"] = "authorization_code"
            }));

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        var accessToken = json.GetProperty("access_token").GetString() ?? "";
        var refreshToken = json.GetProperty("refresh_token").GetString() ?? "";
        var expiresIn = json.GetProperty("expires_in").GetInt32();
        var oaId = json.TryGetProperty("oa_id", out var oaIdEl) ? oaIdEl.GetString() ?? "" : "";

        var config = await _db.ZaloOaConfigs.IgnoreQueryFilters()
            .FirstOrDefaultAsync(z => z.TenantId == tenantId);

        if (config == null)
        {
            config = new ZaloOaConfig { TenantId = tenantId };
            _db.ZaloOaConfigs.Add(config);
        }

        config.OaId = oaId;
        config.AccessTokenEncrypted = _protector.Protect(accessToken);
        config.RefreshTokenEncrypted = _protector.Protect(refreshToken);
        config.TokenExpiresAt = DateTime.UtcNow.AddSeconds(expiresIn);
        config.IsActive = true;

        await _db.SaveChangesAsync();
    }

    public async Task SendMessageAsync(Guid tenantId, string phoneNumber, string message, string messageType)
    {
        var accessToken = await GetValidAccessTokenAsync(tenantId);
        if (accessToken == null) return;

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Add("access_token", accessToken);

        var payload = new
        {
            recipient = new { user_id = phoneNumber },
            message = new { text = message }
        };

        var response = await client.PostAsJsonAsync("https://openapi.zalo.me/v2.0/oa/message", payload);

        var log = new ZaloMessageLog
        {
            TenantId = tenantId,
            MessageType = messageType,
            TemplateData = message,
            Status = response.IsSuccessStatusCode ? ZaloMessageStatus.Sent : ZaloMessageStatus.Failed,
            SentAt = DateTime.UtcNow,
            ErrorMessage = response.IsSuccessStatusCode ? null : await response.Content.ReadAsStringAsync()
        };
        _db.ZaloMessageLogs.Add(log);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> IsConnectedAsync(Guid tenantId)
    {
        return await _db.ZaloOaConfigs.IgnoreQueryFilters()
            .AnyAsync(z => z.TenantId == tenantId && z.IsActive);
    }

    public async Task DisconnectAsync(Guid tenantId)
    {
        var config = await _db.ZaloOaConfigs.IgnoreQueryFilters()
            .FirstOrDefaultAsync(z => z.TenantId == tenantId);
        if (config != null)
        {
            config.IsActive = false;
            await _db.SaveChangesAsync();
        }
    }

    private async Task<string?> GetValidAccessTokenAsync(Guid tenantId)
    {
        var config = await _db.ZaloOaConfigs.IgnoreQueryFilters()
            .FirstOrDefaultAsync(z => z.TenantId == tenantId && z.IsActive);
        if (config == null) return null;

        // Refresh if expiring within 5 minutes
        if (config.TokenExpiresAt <= DateTime.UtcNow.AddMinutes(5))
        {
            await RefreshTokenAsync(config);
        }

        return _protector.Unprotect(config.AccessTokenEncrypted);
    }

    private async Task RefreshTokenAsync(ZaloOaConfig config)
    {
        var appId = _configuration["Zalo:AppId"] ?? "";
        var appSecret = _configuration["Zalo:AppSecret"] ?? "";
        var refreshToken = _protector.Unprotect(config.RefreshTokenEncrypted);

        var client = _httpClientFactory.CreateClient();
        var response = await client.PostAsync("https://oauth.zaloapp.com/v4/oa/access_token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["app_id"] = appId,
                ["app_secret"] = appSecret,
                ["refresh_token"] = refreshToken,
                ["grant_type"] = "refresh_token"
            }));

        if (!response.IsSuccessStatusCode) return;

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var newAccessToken = json.GetProperty("access_token").GetString() ?? "";
        var newRefreshToken = json.GetProperty("refresh_token").GetString() ?? "";
        var expiresIn = json.GetProperty("expires_in").GetInt32();

        config.AccessTokenEncrypted = _protector.Protect(newAccessToken);
        config.RefreshTokenEncrypted = _protector.Protect(newRefreshToken);
        config.TokenExpiresAt = DateTime.UtcNow.AddSeconds(expiresIn);

        await _db.SaveChangesAsync();
    }
}
