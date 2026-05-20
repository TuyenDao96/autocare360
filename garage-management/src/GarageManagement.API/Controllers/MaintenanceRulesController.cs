using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/maintenance-rules")]
[Authorize]
public class MaintenanceRulesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public MaintenanceRulesController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetRules()
    {
        var rules = await _db.MaintenanceRules
            .Where(r => r.IsActive)
            .Select(r => new { r.Id, r.ServiceType, r.IntervalMonths, r.IntervalKm, r.ReminderDaysBefore, r.IsActive })
            .ToListAsync();
        return Ok(rules);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRule([FromBody] MaintenanceRuleRequest request)
    {
        var rule = new MaintenanceRule
        {
            TenantId = _tenantContext.TenantId,
            ServiceType = request.ServiceType,
            IntervalMonths = request.IntervalMonths,
            IntervalKm = request.IntervalKm,
            ReminderDaysBefore = request.ReminderDaysBefore,
            IsActive = true
        };
        _db.MaintenanceRules.Add(rule);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetRules), new { id = rule.Id }, rule);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateRule(Guid id, [FromBody] MaintenanceRuleRequest request)
    {
        var rule = await _db.MaintenanceRules.FindAsync(id);
        if (rule == null) return NotFound();

        rule.ServiceType = request.ServiceType;
        rule.IntervalMonths = request.IntervalMonths;
        rule.IntervalKm = request.IntervalKm;
        rule.ReminderDaysBefore = request.ReminderDaysBefore;
        await _db.SaveChangesAsync();
        return Ok(rule);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRule(Guid id)
    {
        var rule = await _db.MaintenanceRules.FindAsync(id);
        if (rule == null) return NotFound();
        rule.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/vehicles")]
[Authorize]
public class VehicleRemindersController : ControllerBase
{
    private readonly AppDbContext _db;

    public VehicleRemindersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("{id}/reminders")]
    public async Task<IActionResult> GetReminders(Guid id)
    {
        var logs = await _db.ReminderLogs
            .Include(l => l.Rule)
            .Where(l => l.VehicleId == id)
            .OrderByDescending(l => l.SentAt)
            .Select(l => new
            {
                l.Id,
                l.SentAt,
                l.Channel,
                l.Status,
                Rule = new { l.Rule.ServiceType, l.Rule.IntervalMonths, l.Rule.IntervalKm }
            })
            .ToListAsync();

        return Ok(logs);
    }
}

public record MaintenanceRuleRequest(string ServiceType, int? IntervalMonths, int? IntervalKm, int ReminderDaysBefore);
