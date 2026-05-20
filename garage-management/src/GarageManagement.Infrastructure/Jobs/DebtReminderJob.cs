using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GarageManagement.Infrastructure.Jobs;

public class DebtReminderJob
{
    private readonly AppDbContext _db;
    private readonly ILogger<DebtReminderJob> _logger;

    public DebtReminderJob(AppDbContext db, ILogger<DebtReminderJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [Queue("debt")]
    public async Task ExecuteAsync()
    {
        _logger.LogInformation("Starting debt reminder job at {Time}", DateTime.UtcNow);

        // Find overdue invoices (issued but not paid, past due date)
        var overdueInvoices = await _db.Invoices
            .IgnoreQueryFilters()
            .Include(i => i.Payments)
            .Include(i => i.RepairOrder)
                .ThenInclude(r => r.Customer)
            .Where(i => i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Partial)
            .Where(i => i.IssuedAt < DateTime.UtcNow.AddDays(-7)) // 7 days overdue
            .ToListAsync();

        foreach (var invoice in overdueInvoices)
        {
            var customer = invoice.RepairOrder?.Customer;
            if (customer?.Phone == null) continue;

            var tenantId = invoice.TenantId;
            var isConnected = await _db.ZaloOaConfigs
                .IgnoreQueryFilters()
                .AnyAsync(z => z.TenantId == tenantId && z.IsActive);

            if (!isConnected) continue;

            var balance = invoice.TotalAmount - invoice.Payments.Sum(p => p.Amount);
            var message = $"Nhắc nhở thanh toán: Hóa đơn #{invoice.InvoiceNumber} số tiền {balance:N0} VND đã quá hạn. Vui lòng thanh toán sớm.";
            BackgroundJob.Enqueue<ZaloMessageJob>(j => j.SendAsync(tenantId, customer.Phone, message, "debt_reminder"));
        }

        // Find overdue installments
        var overdueInstallments = await _db.PaymentPlanInstallments
            .IgnoreQueryFilters()
            .Include(i => i.PaymentPlan)
                .ThenInclude(p => p.Customer)
            .Where(i => i.Status == InstallmentStatus.Pending && i.DueDate < DateTime.UtcNow)
            .ToListAsync();

        foreach (var installment in overdueInstallments)
        {
            installment.Status = InstallmentStatus.Overdue;
        }

        await _db.SaveChangesAsync();
    }
}

public class InstallmentOverdueJob
{
    private readonly AppDbContext _db;
    private readonly ILogger<InstallmentOverdueJob> _logger;

    public InstallmentOverdueJob(AppDbContext db, ILogger<InstallmentOverdueJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [Queue("debt")]
    public async Task ExecuteAsync()
    {
        // Mark overdue installments
        var overdueInstallments = await _db.PaymentPlanInstallments
            .IgnoreQueryFilters()
            .Include(i => i.PaymentPlan)
            .Where(i => i.Status == InstallmentStatus.Pending && i.DueDate < DateTime.UtcNow)
            .ToListAsync();

        foreach (var installment in overdueInstallments)
        {
            installment.Status = InstallmentStatus.Overdue;
        }

        // Check for defaulted payment plans (all installments overdue)
        var activePlans = await _db.PaymentPlans
            .IgnoreQueryFilters()
            .Include(p => p.Installments)
            .Where(p => p.Status == PaymentPlanStatus.Active)
            .ToListAsync();

        foreach (var plan in activePlans)
        {
            var allOverdue = plan.Installments.All(i => i.Status == InstallmentStatus.Overdue);
            if (allOverdue && plan.Installments.Any())
                plan.Status = PaymentPlanStatus.Defaulted;

            var allPaid = plan.Installments.All(i => i.Status == InstallmentStatus.Paid);
            if (allPaid && plan.Installments.Any())
                plan.Status = PaymentPlanStatus.Completed;
        }

        await _db.SaveChangesAsync();
    }
}
