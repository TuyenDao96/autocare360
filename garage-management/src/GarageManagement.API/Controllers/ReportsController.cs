using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public class AdvancedReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public AdvancedReportsController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    private Guid? BranchFilter => _tenantContext.Role == "BranchManager" ? _tenantContext.BranchId : null;

    // GET /api/v1/reports/revenue?group_by=branch&period=monthly&from=&to=
    [HttpGet("revenue")]
    public async Task<IActionResult> GetRevenue(
        [FromQuery] string groupBy = "branch",
        [FromQuery] string period = "monthly",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null)
    {
        var fromDate = from ?? DateTime.UtcNow.AddMonths(-6);
        var toDate = to ?? DateTime.UtcNow;

        var query = _db.RepairOrders
            .Include(r => r.Branch)
            .Where(r => r.Status == RepairOrderStatus.Completed
                && r.CompletedAt >= fromDate
                && r.CompletedAt <= toDate);

        if (BranchFilter.HasValue)
            query = query.Where(r => r.BranchId == BranchFilter.Value);

        var orders = await query.ToListAsync();

        var result = groupBy switch
        {
            "branch" => orders
                .GroupBy(r => new { r.BranchId, r.Branch.Name })
                .Select(g => new
                {
                    BranchId = g.Key.BranchId,
                    BranchName = g.Key.Name,
                    Revenue = g.Sum(r => r.TotalAmount),
                    OrderCount = g.Count()
                })
                .OrderByDescending(x => x.Revenue)
                .ToList<object>(),
            _ => orders
                .GroupBy(r => period == "monthly"
                    ? new DateTime(r.CompletedAt!.Value.Year, r.CompletedAt.Value.Month, 1)
                    : r.CompletedAt!.Value.Date)
                .Select(g => new
                {
                    Period = g.Key,
                    Revenue = g.Sum(r => r.TotalAmount),
                    OrderCount = g.Count()
                })
                .OrderBy(x => x.Period)
                .ToList<object>()
        };

        return Ok(result);
    }

    // GET /api/v1/reports/technician-kpi?branch_id=&from=&to=
    [HttpGet("technician-kpi")]
    public async Task<IActionResult> GetTechnicianKpi(
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        var fromDate = from ?? DateTime.UtcNow.AddMonths(-3);
        var toDate = to ?? DateTime.UtcNow;

        var effectiveBranchId = BranchFilter ?? branchId;

        var query = _db.RepairOrderAssignments
            .Include(a => a.RepairOrder)
            .Include(a => a.Technician)
            .Where(a => a.RepairOrder.Status == RepairOrderStatus.Completed
                && a.RepairOrder.CompletedAt >= fromDate
                && a.RepairOrder.CompletedAt <= toDate);

        if (effectiveBranchId.HasValue)
            query = query.Where(a => a.RepairOrder.BranchId == effectiveBranchId.Value);

        var assignments = await query.ToListAsync();

        var result = assignments
            .GroupBy(a => new { a.TechnicianId, a.Technician.FullName })
            .Select(g => new
            {
                TechnicianId = g.Key.TechnicianId,
                TechnicianName = g.Key.FullName,
                OrdersCompleted = g.Count(),
                RevenueGenerated = g.Sum(a => a.RepairOrder.TotalAmount),
                AvgHours = g.Average(a => a.RepairOrder.CompletedAt.HasValue
                    ? (a.RepairOrder.CompletedAt.Value - a.RepairOrder.ReceivedAt).TotalHours
                    : 0)
            })
            .OrderByDescending(x => x.OrdersCompleted)
            .ToList();

        return Ok(result);
    }

    // GET /api/v1/reports/inventory?branch_id=
    [HttpGet("inventory")]
    public async Task<IActionResult> GetInventory([FromQuery] Guid? branchId)
    {
        var effectiveBranchId = BranchFilter ?? branchId;

        var query = _db.BranchStocks
            .Include(bs => bs.Part)
            .Include(bs => bs.Branch)
            .AsQueryable();

        if (effectiveBranchId.HasValue)
            query = query.Where(bs => bs.BranchId == effectiveBranchId.Value);

        var stocks = await query.ToListAsync();

        var result = new
        {
            TotalStockValue = stocks.Sum(bs => bs.Quantity * bs.Part.DefaultPrice),
            LowStockItems = stocks.Where(bs => bs.Quantity <= bs.Part.LowStockThreshold)
                .Select(bs => new { PartCode = bs.Part.Code, PartName = bs.Part.Name, bs.Quantity, bs.Part.LowStockThreshold, BranchName = bs.Branch.Name })
                .ToList(),
            TopItems = stocks.OrderByDescending(bs => bs.Quantity)
                .Take(10)
                .Select(bs => new { bs.Part.Code, bs.Part.Name, bs.Quantity, StockValue = bs.Quantity * bs.Part.DefaultPrice })
                .ToList()
        };

        return Ok(result);
    }

    // GET /api/v1/reports/customers?type=new_vs_returning&from=&to=
    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] string type = "new_vs_returning",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null)
    {
        var fromDate = from ?? DateTime.UtcNow.AddMonths(-3);
        var toDate = to ?? DateTime.UtcNow;

        if (type == "top")
        {
            var topCustomers = await _db.RepairOrders
                .Include(r => r.Customer)
                .Where(r => r.Status == RepairOrderStatus.Completed
                    && r.CompletedAt >= fromDate && r.CompletedAt <= toDate)
                .GroupBy(r => new { r.CustomerId, r.Customer.FullName, r.Customer.Phone })
                .Select(g => new
                {
                    CustomerId = g.Key.CustomerId,
                    CustomerName = g.Key.FullName,
                    Phone = g.Key.Phone,
                    TotalSpent = g.Sum(r => r.TotalAmount),
                    OrderCount = g.Count()
                })
                .OrderByDescending(x => x.TotalSpent)
                .Take(20)
                .ToListAsync();

            return Ok(topCustomers);
        }

        // new_vs_returning
        var allOrders = await _db.RepairOrders
            .Where(r => r.ReceivedAt >= fromDate && r.ReceivedAt <= toDate)
            .GroupBy(r => r.CustomerId)
            .Select(g => new { CustomerId = g.Key, OrderCount = g.Count(), FirstOrder = g.Min(r => r.ReceivedAt) })
            .ToListAsync();

        return Ok(new
        {
            NewCustomers = allOrders.Count(c => c.FirstOrder >= fromDate),
            ReturningCustomers = allOrders.Count(c => c.FirstOrder < fromDate),
            Total = allOrders.Count
        });
    }

    // GET /api/v1/reports/debt-aging?branch_id=
    [HttpGet("debt-aging")]
    public async Task<IActionResult> GetDebtAging([FromQuery] Guid? branchId)
    {
        var effectiveBranchId = BranchFilter ?? branchId;
        var now = DateTime.UtcNow;

        var query = _db.Invoices
            .Include(i => i.RepairOrder)
                .ThenInclude(r => r.Customer)
            .Include(i => i.Payments)
            .Where(i => i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Partial);

        if (effectiveBranchId.HasValue)
            query = query.Where(i => i.RepairOrder.BranchId == effectiveBranchId.Value);

        var invoices = await query.ToListAsync();

        var aging = invoices
            .Where(i => i.RemainingBalance > 0)
            .Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                CustomerName = i.RepairOrder.Customer.FullName,
                CustomerPhone = i.RepairOrder.Customer.Phone,
                i.TotalAmount,
                Balance = i.RemainingBalance,
                IssuedAt = i.IssuedAt ?? i.CreatedAt,
                DaysOverdue = (int)(now - (i.IssuedAt ?? i.CreatedAt)).TotalDays,
                Bucket = GetAgingBucket((int)(now - (i.IssuedAt ?? i.CreatedAt)).TotalDays)
            })
            .OrderByDescending(x => x.DaysOverdue)
            .ToList();

        var summary = new
        {
            Current = aging.Where(x => x.DaysOverdue <= 30).Sum(x => x.Balance),
            Days31_60 = aging.Where(x => x.DaysOverdue > 30 && x.DaysOverdue <= 60).Sum(x => x.Balance),
            Days61_90 = aging.Where(x => x.DaysOverdue > 60 && x.DaysOverdue <= 90).Sum(x => x.Balance),
            Over90 = aging.Where(x => x.DaysOverdue > 90).Sum(x => x.Balance),
            TotalOutstanding = aging.Sum(x => x.Balance)
        };

        return Ok(new { Summary = summary, Items = aging });
    }

    private static string GetAgingBucket(int daysOverdue) => daysOverdue switch
    {
        <= 30 => "0-30",
        <= 60 => "31-60",
        <= 90 => "61-90",
        _ => "90+"
    };
}

[ApiController]
[Route("api/v1/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public DashboardController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard()
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var branchFilter = _tenantContext.Role == "BranchManager" ? _tenantContext.BranchId : null;

        var ordersQuery = _db.RepairOrders.AsQueryable();
        if (branchFilter.HasValue) ordersQuery = ordersQuery.Where(r => r.BranchId == branchFilter.Value);

        var activeOrders = await ordersQuery
            .CountAsync(r => r.Status != RepairOrderStatus.Completed && r.Status != RepairOrderStatus.Cancelled);

        var completedThisMonth = await ordersQuery
            .CountAsync(r => r.Status == RepairOrderStatus.Completed && r.CompletedAt >= monthStart);

        var revenueThisMonth = await ordersQuery
            .Where(r => r.Status == RepairOrderStatus.Completed && r.CompletedAt >= monthStart)
            .SumAsync(r => r.TotalAmount);

        var outstandingDebt = await _db.Invoices
            .Include(i => i.Payments)
            .Where(i => i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Partial)
            .SumAsync(i => i.TotalAmount - i.Payments.Sum(p => p.Amount));

        var lowStockCount = await _db.BranchStocks
            .Include(bs => bs.Part)
            .CountAsync(bs => bs.Quantity <= bs.Part.LowStockThreshold);

        return Ok(new
        {
            ActiveOrders = activeOrders,
            CompletedThisMonth = completedThisMonth,
            RevenueThisMonth = revenueThisMonth,
            OutstandingDebt = outstandingDebt,
            LowStockAlerts = lowStockCount,
            LastUpdated = now
        });
    }
}
