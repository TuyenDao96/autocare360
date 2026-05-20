using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GarageManagement.Infrastructure.Jobs;

public class MaintenanceReminderJob
{
    private readonly AppDbContext _db;
    private readonly IZaloOaService _zaloService;
    private readonly ILogger<MaintenanceReminderJob> _logger;

    public MaintenanceReminderJob(AppDbContext db, IZaloOaService zaloService, ILogger<MaintenanceReminderJob> logger)
    {
        _db = db;
        _zaloService = zaloService;
        _logger = logger;
    }

    [Queue("maintenance")]
    public async Task ExecuteAsync()
    {
        _logger.LogInformation("Starting maintenance reminder job at {Time}", DateTime.UtcNow);

        // Get all tenants with active Zalo OA
        var activeZaloTenants = await _db.ZaloOaConfigs
            .IgnoreQueryFilters()
            .Where(z => z.IsActive)
            .Select(z => z.TenantId)
            .ToListAsync();

        foreach (var tenantId in activeZaloTenants)
        {
            try
            {
                await ProcessTenantRemindersAsync(tenantId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing reminders for tenant {TenantId}", tenantId);
            }
        }
    }

    private async Task ProcessTenantRemindersAsync(Guid tenantId)
    {
        var rules = await _db.MaintenanceRules
            .IgnoreQueryFilters()
            .Where(r => r.TenantId == tenantId && r.IsActive)
            .ToListAsync();

        if (!rules.Any()) return;

        var vehicles = await _db.Vehicles
            .IgnoreQueryFilters()
            .Include(v => v.Customer)
            .Where(v => v.TenantId == tenantId)
            .ToListAsync();

        foreach (var vehicle in vehicles)
        {
            if (string.IsNullOrEmpty(vehicle.Customer?.Phone)) continue;

            // Get last completed repair order for this vehicle
            var lastOrder = await _db.RepairOrders
                .IgnoreQueryFilters()
                .Where(r => r.VehicleId == vehicle.Id && r.Status == RepairOrderStatus.Completed)
                .OrderByDescending(r => r.CompletedAt)
                .FirstOrDefaultAsync();

            foreach (var rule in rules)
            {
                if (await ShouldSendReminderAsync(tenantId, vehicle, rule, lastOrder))
                {
                    var message = $"Nhắc nhở bảo dưỡng: Xe {vehicle.PlateNumber} cần {rule.ServiceType}. Vui lòng liên hệ garage để đặt lịch.";
                    BackgroundJob.Enqueue<ZaloMessageJob>(j => j.SendAsync(tenantId, vehicle.Customer.Phone, message, "maintenance_reminder"));

                    var log = new ReminderLog
                    {
                        TenantId = tenantId,
                        VehicleId = vehicle.Id,
                        RuleId = rule.Id,
                        SentAt = DateTime.UtcNow,
                        Channel = "zalo",
                        Status = "queued"
                    };
                    _db.ReminderLogs.Add(log);
                }
            }
        }

        await _db.SaveChangesAsync();
    }

    private async Task<bool> ShouldSendReminderAsync(Guid tenantId, Vehicle vehicle, MaintenanceRule rule, RepairOrder? lastOrder)
    {
        // Check deduplication: don't send if already sent within the interval
        var recentLog = await _db.ReminderLogs
            .IgnoreQueryFilters()
            .Where(l => l.VehicleId == vehicle.Id && l.RuleId == rule.Id)
            .OrderByDescending(l => l.SentAt)
            .FirstOrDefaultAsync();

        if (recentLog != null && rule.IntervalMonths.HasValue)
        {
            var nextReminderDate = recentLog.SentAt.AddMonths(rule.IntervalMonths.Value);
            if (DateTime.UtcNow < nextReminderDate) return false;
        }

        // Time-based check
        if (rule.IntervalMonths.HasValue && lastOrder?.CompletedAt != null)
        {
            var dueDate = lastOrder.CompletedAt.Value.AddMonths(rule.IntervalMonths.Value)
                .AddDays(-rule.ReminderDaysBefore);
            if (DateTime.UtcNow >= dueDate) return true;
        }
        else if (rule.IntervalMonths.HasValue && lastOrder == null)
        {
            // No service history — send initial reminder
            return true;
        }

        return false;
    }
}

public class ZaloMessageJob
{
    private readonly IZaloOaService _zaloService;
    private readonly ILogger<ZaloMessageJob> _logger;

    public ZaloMessageJob(IZaloOaService zaloService, ILogger<ZaloMessageJob> logger)
    {
        _zaloService = zaloService;
        _logger = logger;
    }

    [Queue("zalo")]
    public async Task SendAsync(Guid tenantId, string phoneNumber, string message, string messageType)
    {
        try
        {
            await _zaloService.SendMessageAsync(tenantId, phoneNumber, message, messageType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Zalo message to {Phone} for tenant {TenantId}", phoneNumber, tenantId);
            throw; // Hangfire will retry
        }
    }
}
