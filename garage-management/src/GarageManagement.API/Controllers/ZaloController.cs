using GarageManagement.Application.Interfaces;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/zalo")]
[Authorize]
public class ZaloController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IZaloOaService _zaloService;
    private readonly IConfiguration _configuration;

    public ZaloController(AppDbContext db, ITenantContext tenantContext, IZaloOaService zaloService, IConfiguration configuration)
    {
        _db = db;
        _tenantContext = tenantContext;
        _zaloService = zaloService;
        _configuration = configuration;
    }

    // GET /api/v1/zalo/status
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
    {
        var tenantId = _tenantContext.TenantId;
        var config = await _db.ZaloOaConfigs.IgnoreQueryFilters()
            .FirstOrDefaultAsync(z => z.TenantId == tenantId);

        return Ok(new
        {
            IsConnected = config?.IsActive ?? false,
            OaId = config?.OaId,
            TokenExpiresAt = config?.TokenExpiresAt
        });
    }

    // POST /api/v1/zalo/connect - returns OAuth2 URL
    [HttpPost("connect")]
    public async Task<IActionResult> Connect()
    {
        var tenantId = _tenantContext.TenantId;
        var redirectUri = $"{Request.Scheme}://{Request.Host}/api/v1/zalo/callback";
        var url = await _zaloService.GetAuthorizationUrlAsync(tenantId, redirectUri);
        return Ok(new { authorizationUrl = url });
    }

    // GET /api/v1/zalo/callback - OAuth2 callback
    [HttpGet("callback")]
    [AllowAnonymous]
    public async Task<IActionResult> Callback([FromQuery] string code, [FromQuery] string state)
    {
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state))
            return BadRequest(new { error = "Invalid callback parameters." });

        if (!Guid.TryParse(state, out var tenantId))
            return BadRequest(new { error = "Invalid state parameter." });

        var redirectUri = $"{Request.Scheme}://{Request.Host}/api/v1/zalo/callback";
        await _zaloService.ExchangeCodeForTokenAsync(tenantId, code, redirectUri);

        // Redirect to frontend settings page
        return Redirect("/settings/zalo?connected=true");
    }

    // DELETE /api/v1/zalo/disconnect
    [HttpDelete("disconnect")]
    public async Task<IActionResult> Disconnect()
    {
        await _zaloService.DisconnectAsync(_tenantContext.TenantId);
        return NoContent();
    }

    // GET /api/v1/zalo/logs
    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var logs = await _db.ZaloMessageLogs
            .Include(l => l.Customer)
            .OrderByDescending(l => l.SentAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new
            {
                l.Id,
                l.MessageType,
                l.Status,
                l.SentAt,
                l.ErrorMessage,
                Customer = l.Customer != null ? new { l.Customer.FullName, l.Customer.Phone } : null
            })
            .ToListAsync();

        return Ok(logs);
    }
}
