using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1")]
public class OnboardingController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;

    public OnboardingController(
        AppDbContext db,
        IPasswordHasher passwordHasher,
        IEmailService emailService,
        IConfiguration configuration)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
        _configuration = configuration;
    }

    // POST /api/v1/register
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        // Validate slug uniqueness
        var slug = request.GarageName.ToLower().Replace(" ", "-").Replace("'", "");
        var exists = await _db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Slug == slug);
        if (exists)
            return Conflict(new { error = "A garage with this name already exists." });

        // Check email uniqueness
        var emailExists = await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == request.Email);
        if (emailExists)
            return Conflict(new { error = "An account with this email already exists." });

        var verificationToken = Guid.NewGuid().ToString("N");

        var tenant = new Tenant
        {
            Name = request.GarageName,
            Slug = slug,
            ContactEmail = request.Email,
            Status = TenantStatus.Pending,
            EmailVerificationToken = verificationToken,
            EmailVerified = false
        };
        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync();

        // Send verification email
        var baseUrl = _configuration["App:BaseUrl"] ?? $"{Request.Scheme}://{Request.Host}";
        var verificationUrl = $"{baseUrl}/verify-email?token={verificationToken}";

        try
        {
            await _emailService.SendVerificationEmailAsync(request.Email, request.GarageName, verificationUrl);
        }
        catch
        {
            // Don't fail registration if email fails — log and continue
        }

        return Ok(new
        {
            message = "Registration successful. Please check your email to verify your account.",
            tenantId = tenant.Id
        });
    }

    // GET /api/v1/verify-email?token=
    [HttpGet("verify-email")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token)
    {
        var tenant = await _db.Tenants.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.EmailVerificationToken == token);

        if (tenant == null)
            return BadRequest(new { error = "Invalid or expired verification token." });

        if (tenant.EmailVerified)
            return Ok(new { message = "Email already verified." });

        // Auto-provision the tenant
        await ProvisionTenantAsync(tenant);

        return Ok(new { message = "Email verified successfully. Your account is now active.", tenantId = tenant.Id });
    }

    private async Task ProvisionTenantAsync(Tenant tenant)
    {
        tenant.EmailVerified = true;
        tenant.EmailVerificationToken = null;
        tenant.Status = TenantStatus.Active;

        // Create default branch
        var branch = new Branch
        {
            TenantId = tenant.Id,
            Name = "Main Branch",
            Address = "",
            Phone = "",
            IsActive = true
        };
        _db.Branches.Add(branch);

        // Generate a password reset token so the new admin can set their password
        var resetToken = Guid.NewGuid().ToString("N");

        // Create SuperAdmin user with a random unusable password; user must set password via the reset link
        var adminUser = new User
        {
            TenantId = tenant.Id,
            Email = tenant.ContactEmail,
            FullName = "Admin",
            Role = UserRole.SuperAdmin,
            PasswordHash = _passwordHasher.Hash(Guid.NewGuid().ToString()),
            IsActive = true,
            PasswordResetToken = resetToken,
            PasswordResetTokenExpiresAt = DateTime.UtcNow.AddHours(72)
        };
        _db.Users.Add(adminUser);

        // Assign Pro trial plan
        var proPlan = await _db.SubscriptionPlans.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Name == "Pro");

        if (proPlan != null)
        {
            var subscription = new TenantSubscription
            {
                TenantId = tenant.Id,
                PlanId = proPlan.Id,
                Status = SubscriptionStatus.Trial,
                TrialEndsAt = DateTime.UtcNow.AddDays(14),
                CurrentPeriodStart = DateTime.UtcNow,
                CurrentPeriodEnd = DateTime.UtcNow.AddDays(14)
            };
            _db.TenantSubscriptions.Add(subscription);
        }

        await _db.SaveChangesAsync();

        // Send welcome email with "Set your password" link
        var baseUrl = _configuration["App:BaseUrl"] ?? "http://localhost:3000";
        var setPasswordUrl = $"{baseUrl}/set-password?token={resetToken}";
        var subject = $"Welcome to Garage Management — Set Your Password";
        var htmlBody = $@"
<p>Hello,</p>
<p>Your garage <strong>{tenant.Name}</strong> has been successfully created.</p>
<p>To get started, please set your password by clicking the link below. This link expires in 72 hours.</p>
<p><a href=""{setPasswordUrl}"">Set Your Password</a></p>
<p>If you did not register, please ignore this email.</p>";

        try
        {
            await _emailService.SendEmailAsync(tenant.ContactEmail!, subject, htmlBody);
        }
        catch
        {
            // Don't fail provisioning if email fails — log and continue
        }
    }

    // POST /api/v1/subscription/change-plan
    [HttpPost("subscription/change-plan")]
    [Authorize]
    public async Task<IActionResult> ChangePlan([FromBody] ChangePlanRequest request, [FromServices] ITenantContext tenantContext)
    {
        var tenantId = tenantContext.TenantId;

        var newPlan = await _db.SubscriptionPlans.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == request.PlanId);
        if (newPlan == null) return NotFound(new { error = "Plan not found." });

        var sub = await _db.TenantSubscriptions.IgnoreQueryFilters()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId);

        if (sub == null) return NotFound(new { error = "No active subscription found." });

        // Downgrade validation
        if (newPlan.PriceMonthly < sub.Plan.PriceMonthly)
        {
            var branchCount = await _db.Branches.IgnoreQueryFilters().CountAsync(b => b.TenantId == tenantId);
            var userCount = await _db.Users.IgnoreQueryFilters().CountAsync(u => u.TenantId == tenantId);

            if (branchCount > newPlan.MaxBranches)
                return UnprocessableEntity(new { error = $"Cannot downgrade: you have {branchCount} branches but the target plan allows {newPlan.MaxBranches}." });

            if (userCount > newPlan.MaxUsers)
                return UnprocessableEntity(new { error = $"Cannot downgrade: you have {userCount} users but the target plan allows {newPlan.MaxUsers}." });
        }

        sub.PlanId = request.PlanId;
        sub.Status = SubscriptionStatus.Active;
        await _db.SaveChangesAsync();

        return Ok(new { message = "Plan changed successfully.", PlanName = newPlan.Name });
    }
}

// GET /api/v1/usage
[ApiController]
[Route("api/v1/usage")]
[Authorize]
public class UsageController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public UsageController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsage()
    {
        var tenantId = _tenantContext.TenantId;

        var subscription = await _db.TenantSubscriptions.IgnoreQueryFilters()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId);

        var branchCount = await _db.Branches.IgnoreQueryFilters().CountAsync(b => b.TenantId == tenantId);
        var userCount = await _db.Users.IgnoreQueryFilters().CountAsync(u => u.TenantId == tenantId);
        var ordersThisMonth = await _db.RepairOrders.IgnoreQueryFilters()
            .CountAsync(r => r.TenantId == tenantId && r.ReceivedAt >= DateTime.UtcNow.AddMonths(-1));

        string planName = subscription?.Plan?.Name ?? "Free";
        string subscriptionStatus = subscription != null
            ? subscription.Status.ToString()
            : "Active";
        string? trialEndsAt = subscription?.TrialEndsAt?.ToString("o");
        string? currentPeriodEnd = subscription?.CurrentPeriodEnd.ToString("o");

        int maxBranches = subscription?.Plan?.MaxBranches ?? 999;
        int maxUsers = subscription?.Plan?.MaxUsers ?? 999;
        int maxOrdersPerMonth = subscription?.Plan?.MaxOrdersPerMonth ?? 999;
        int maxStorageMb = subscription?.Plan?.MaxStorageMb ?? 999;

        return Ok(new
        {
            planName,
            subscriptionStatus,
            trialEndsAt,
            currentPeriodEnd,
            branches = branchCount,
            maxBranches,
            users = userCount,
            maxUsers,
            ordersThisMonth,
            maxOrdersPerMonth,
            storageMb = 0,
            maxStorageMb
        });
    }
}

public record RegisterRequest(string GarageName, string Email);
public record ChangePlanRequest(Guid PlanId);

// GET /api/v1/subscription/plans
[ApiController]
[Route("api/v1/subscription")]
[Authorize]
public class SubscriptionPlansController : ControllerBase
{
    private readonly AppDbContext _db;

    public SubscriptionPlansController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans()
    {
        var plans = await _db.SubscriptionPlans.IgnoreQueryFilters()
            .Where(p => p.IsActive)
            .OrderBy(p => p.PriceMonthly)
            .Select(p => new
            {
                id = p.Id,
                name = p.Name,
                priceMonthly = p.PriceMonthly,
                maxBranches = p.MaxBranches,
                maxUsers = p.MaxUsers,
                maxOrdersPerMonth = p.MaxOrdersPerMonth
            })
            .ToListAsync();

        return Ok(plans);
    }
}
