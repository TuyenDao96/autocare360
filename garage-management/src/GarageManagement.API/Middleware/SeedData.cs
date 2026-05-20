using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GarageManagement.API.Middleware;

public static class SeedData
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var db = serviceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = serviceProvider.GetRequiredService<IPasswordHasher>();

        if (await db.Tenants.AnyAsync())
            return;

        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Name = "Demo Garage",
            Slug = "demo-garage",
            PrimaryColor = "#1890ff",
            SecondaryColor = "#52c41a"
        };
        db.Tenants.Add(tenant);

        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.Id,
            Name = "Main Branch",
            Address = "123 Main Street",
            Phone = "0901234567",
            IsActive = true
        };
        db.Branches.Add(branch);

        var adminUser = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.Id,
            Email = "admin@demo-garage.com",
            FullName = "System Admin",
            Role = UserRole.SuperAdmin,
            PasswordHash = passwordHasher.Hash("Admin@123"),
            IsActive = true
        };
        db.Users.Add(adminUser);

        var part1 = new Part
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.Id,
            Code = "OIL-5W30",
            Name = "Engine Oil 5W-30",
            Unit = "liter",
            DefaultPrice = 150000,
            LowStockThreshold = 5
        };
        var part2 = new Part
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.Id,
            Code = "FILTER-OIL",
            Name = "Oil Filter",
            Unit = "piece",
            DefaultPrice = 80000,
            LowStockThreshold = 3
        };
        db.Parts.AddRange(part1, part2);

        var stock1 = new BranchStock
        {
            Id = Guid.NewGuid(),
            PartId = part1.Id,
            BranchId = branch.Id,
            TenantId = tenant.Id,
            Quantity = 20
        };
        var stock2 = new BranchStock
        {
            Id = Guid.NewGuid(),
            PartId = part2.Id,
            BranchId = branch.Id,
            TenantId = tenant.Id,
            Quantity = 10
        };
        db.BranchStocks.AddRange(stock1, stock2);

        // Seed Free plan if it doesn't exist, then create a subscription for the demo tenant
        var freePlan = await db.SubscriptionPlans.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Name == "Free");

        if (freePlan == null)
        {
            freePlan = new SubscriptionPlan
            {
                Name = "Free",
                MaxBranches = 1,
                MaxUsers = 5,
                MaxOrdersPerMonth = 50,
                MaxStorageMb = 500,
                FeaturesJson = "[\"basic_reports\"]",
                PriceMonthly = 0,
                IsActive = true
            };
            db.SubscriptionPlans.Add(freePlan);
        }

        var demoSubscription = new TenantSubscription
        {
            TenantId = tenant.Id,
            PlanId = freePlan.Id,
            Status = SubscriptionStatus.Active,
            CurrentPeriodStart = DateTime.UtcNow,
            CurrentPeriodEnd = DateTime.UtcNow.AddYears(1)
        };
        db.TenantSubscriptions.Add(demoSubscription);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Race condition: another process already seeded
            return;
        }
    }

    public static async Task SeedPlatformAdminAsync(IServiceProvider serviceProvider)
    {
        var db = serviceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = serviceProvider.GetRequiredService<IPasswordHasher>();
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();

        var platformAdminEmail = configuration["PlatformAdmin:Email"] ?? "admin@platform.local";

        // Check if platform admin already exists
        var exists = await db.Users.IgnoreQueryFilters()
            .AnyAsync(u => u.Email == platformAdminEmail && u.Role == UserRole.PlatformAdmin);

        if (exists) return;

        // Create a special "platform" tenant for PlatformAdmin (no real tenant)
        var platformTenant = await db.Tenants.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Slug == "platform");

        if (platformTenant == null)
        {
            try
            {
                platformTenant = new Tenant
                {
                    Id = Guid.NewGuid(),
                    Name = "Platform",
                    Slug = "platform",
                    Status = TenantStatus.Active,
                    EmailVerified = true
                };
                db.Tenants.Add(platformTenant);
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Race condition: another process already created the platform tenant
                db.ChangeTracker.Clear();
                platformTenant = await db.Tenants.IgnoreQueryFilters()
                    .FirstAsync(t => t.Slug == "platform");
            }
        }

        var platformAdmin = new User
        {
            Id = Guid.NewGuid(),
            TenantId = platformTenant.Id,
            Email = platformAdminEmail,
            FullName = "Platform Admin",
            Role = UserRole.PlatformAdmin,
            PasswordHash = passwordHasher.Hash(configuration["PlatformAdmin:Password"] ?? "Admin@123456"),
            IsActive = true
        };
        db.Users.Add(platformAdmin);

        // Seed default subscription plans if not exist
        if (!await db.SubscriptionPlans.AnyAsync())
        {
            db.SubscriptionPlans.AddRange(
                new SubscriptionPlan
                {
                    Name = "Free",
                    MaxBranches = 1,
                    MaxUsers = 5,
                    MaxOrdersPerMonth = 50,
                    MaxStorageMb = 500,
                    FeaturesJson = "[\"basic_reports\"]",
                    PriceMonthly = 0,
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    Name = "Pro",
                    MaxBranches = 5,
                    MaxUsers = 25,
                    MaxOrdersPerMonth = 500,
                    MaxStorageMb = 5000,
                    FeaturesJson = "[\"basic_reports\",\"advanced_reports\",\"zalo_integration\",\"appointments\",\"maintenance_reminders\"]",
                    PriceMonthly = 990000,
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    Name = "Enterprise",
                    MaxBranches = 999,
                    MaxUsers = 999,
                    MaxOrdersPerMonth = 99999,
                    MaxStorageMb = 50000,
                    FeaturesJson = "[\"basic_reports\",\"advanced_reports\",\"zalo_integration\",\"appointments\",\"maintenance_reminders\",\"api_access\",\"white_label\"]",
                    PriceMonthly = 2990000,
                    IsActive = true
                }
            );
        }

        await db.SaveChangesAsync();
    }
}
