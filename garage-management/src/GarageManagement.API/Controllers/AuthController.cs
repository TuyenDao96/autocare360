using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Domain.Exceptions;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtService _jwtService;
    private readonly IOtpService _otpService;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _env;

    public AuthController(
        AppDbContext db,
        IPasswordHasher passwordHasher,
        IJwtService jwtService,
        IOtpService otpService,
        IConfiguration configuration,
        IWebHostEnvironment env)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
        _otpService = otpService;
        _configuration = configuration;
        _env = env;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null || user.PasswordHash == null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid credentials.");

        if (!user.IsActive)
            throw new UnauthorizedException("Account is inactive.");

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshTokenValue = _jwtService.GenerateRefreshToken();
        var tokenHash = HashToken(refreshTokenValue);

        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync();

        Response.Cookies.Append("refreshToken", refreshTokenValue, new CookieOptions
        {
            HttpOnly = true,
            Secure = _configuration.GetValue<bool>("Cookie:Secure", false),
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });

        return Ok(new { accessToken, expiresIn = 900 });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh()
    {
        var refreshTokenValue = Request.Cookies["refreshToken"];
        if (string.IsNullOrEmpty(refreshTokenValue))
            throw new UnauthorizedException("Refresh token not found.");

        var tokenHash = HashToken(refreshTokenValue);
        var storedToken = await _db.RefreshTokens
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash);

        if (storedToken == null)
            throw new UnauthorizedException("Invalid refresh token.");

        if (storedToken.IsRevoked)
        {
            // Possible token theft — revoke all tokens for this user
            var allTokens = await _db.RefreshTokens
                .Where(r => r.UserId == storedToken.UserId && r.RevokedAt == null)
                .ToListAsync();
            foreach (var t in allTokens)
                t.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            throw new UnauthorizedException("Refresh token has been revoked.");
        }

        if (storedToken.IsExpired)
            throw new UnauthorizedException("Refresh token has expired.");

        // Rotate token
        storedToken.RevokedAt = DateTime.UtcNow;

        var newRefreshTokenValue = _jwtService.GenerateRefreshToken();
        var newTokenHash = HashToken(newRefreshTokenValue);
        var newRefreshToken = new RefreshToken
        {
            UserId = storedToken.UserId,
            TokenHash = newTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        _db.RefreshTokens.Add(newRefreshToken);
        await _db.SaveChangesAsync();

        var accessToken = _jwtService.GenerateAccessToken(storedToken.User);

        Response.Cookies.Append("refreshToken", newRefreshTokenValue, new CookieOptions
        {
            HttpOnly = true,
            Secure = _configuration.GetValue<bool>("Cookie:Secure", false),
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });

        return Ok(new { accessToken, expiresIn = 900 });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var refreshTokenValue = Request.Cookies["refreshToken"];
        if (!string.IsNullOrEmpty(refreshTokenValue))
        {
            var tokenHash = HashToken(refreshTokenValue);
            var storedToken = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == tokenHash);
            if (storedToken != null)
                storedToken.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        Response.Cookies.Delete("refreshToken");
        return NoContent();
    }

    [HttpPost("otp/request")]
    [AllowAnonymous]
    public async Task<IActionResult> RequestOtp([FromBody] OtpRequestDto request)
    {
        var otp = await _otpService.GenerateOtpAsync(request.Phone);
        // In production, send via SMS/Zalo. In dev, return in response for testing.
        if (_env.IsDevelopment())
            return Ok(new { message = "OTP sent", devOtp = otp });

        return Ok(new { message = "OTP sent" });
    }

    [HttpPost("otp/verify")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyOtp([FromBody] OtpVerifyDto request)
    {
        var valid = await _otpService.VerifyOtpAsync(request.Phone, request.Otp);
        if (!valid)
            throw new UnauthorizedException("Invalid or expired OTP.");

        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Phone == request.Phone && u.Role == UserRole.Customer);

        if (user == null)
            throw new UnauthorizedException("Customer not found.");

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshTokenValue = _jwtService.GenerateRefreshToken();
        var tokenHash = HashToken(refreshTokenValue);

        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync();

        Response.Cookies.Append("refreshToken", refreshTokenValue, new CookieOptions
        {
            HttpOnly = true,
            Secure = _configuration.GetValue<bool>("Cookie:Secure", false),
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });

        return Ok(new { accessToken, expiresIn = 900 });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
            return BadRequest(new { error = "Token and new password are required." });

        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.PasswordResetToken == request.Token);

        if (user == null)
            return BadRequest(new { error = "Invalid or expired password reset token." });

        if (user.PasswordResetTokenExpiresAt == null || user.PasswordResetTokenExpiresAt < DateTime.UtcNow)
            return BadRequest(new { error = "Password reset token has expired. Please contact support." });

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiresAt = null;

        await _db.SaveChangesAsync();

        return Ok(new { message = "Password set successfully. You can now log in." });
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(bytes);
    }
}

public record LoginRequest(string Email, string Password);
public record OtpRequestDto(string Phone);
public record OtpVerifyDto(string Phone, string Otp);
public record ResetPasswordRequest(string Token, string NewPassword);
