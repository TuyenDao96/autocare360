using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    private readonly ITenantContext? _tenantContext;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext? tenantContext = null)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    // Phase 1 entities
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<RepairOrder> RepairOrders => Set<RepairOrder>();
    public DbSet<RepairOrderItem> RepairOrderItems => Set<RepairOrderItem>();
    public DbSet<RepairOrderStatusHistory> RepairOrderStatusHistories => Set<RepairOrderStatusHistory>();
    public DbSet<RepairOrderAssignment> RepairOrderAssignments => Set<RepairOrderAssignment>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();
    public DbSet<BranchStock> BranchStocks => Set<BranchStock>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Photo> Photos => Set<Photo>();

    // Phase 2+3 entities
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentSlot> AppointmentSlots => Set<AppointmentSlot>();
    public DbSet<ZaloOaConfig> ZaloOaConfigs => Set<ZaloOaConfig>();
    public DbSet<ZaloMessageLog> ZaloMessageLogs => Set<ZaloMessageLog>();
    public DbSet<MaintenanceRule> MaintenanceRules => Set<MaintenanceRule>();
    public DbSet<ReminderLog> ReminderLogs => Set<ReminderLog>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<UsageMetric> UsageMetrics => Set<UsageMetric>();
    public DbSet<PlatformInvoice> PlatformInvoices => Set<PlatformInvoice>();
    public DbSet<PaymentPlan> PaymentPlans => Set<PaymentPlan>();
    public DbSet<PaymentPlanInstallment> PaymentPlanInstallments => Set<PaymentPlanInstallment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Tenant
        modelBuilder.Entity<Tenant>(e =>
        {
            e.HasIndex(t => t.Slug).IsUnique();
            e.Property(t => t.Status).HasConversion<int>();
        });

        // Branch - tenant filter
        modelBuilder.Entity<Branch>(e =>
        {
            e.HasQueryFilter(b => _tenantContext == null || !_tenantContext.IsAuthenticated || b.TenantId == _tenantContext.TenantId);
            e.HasIndex(b => b.TenantId);
            e.HasOne(b => b.Tenant).WithMany(t => t.Branches).HasForeignKey(b => b.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        // User - tenant filter (PlatformAdmin has null TenantId)
        modelBuilder.Entity<User>(e =>
        {
            e.HasQueryFilter(u => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || u.TenantId == _tenantContext.TenantId);
            e.HasIndex(u => u.TenantId);
            e.HasIndex(u => new { u.TenantId, u.Email }).IsUnique().HasFilter("email IS NOT NULL");
            e.HasOne(u => u.Tenant).WithMany(t => t.Users).HasForeignKey(u => u.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(u => u.Branch).WithMany(b => b.Users).HasForeignKey(u => u.BranchId).OnDelete(DeleteBehavior.SetNull);
            e.Property(u => u.Role).HasConversion<int>();
        });

        // RefreshToken
        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(r => r.TokenHash).IsUnique();
            e.HasOne(r => r.User).WithMany(u => u.RefreshTokens).HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // Customer - tenant filter
        modelBuilder.Entity<Customer>(e =>
        {
            e.HasQueryFilter(c => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || c.TenantId == _tenantContext.TenantId);
            e.HasIndex(c => c.TenantId);
            e.HasOne(c => c.Tenant).WithMany().HasForeignKey(c => c.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        // Vehicle - tenant filter
        modelBuilder.Entity<Vehicle>(e =>
        {
            e.HasQueryFilter(v => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || v.TenantId == _tenantContext.TenantId);
            e.HasIndex(v => v.TenantId);
            e.HasIndex(v => new { v.TenantId, v.PlateNumber }).IsUnique();
            e.HasOne(v => v.Tenant).WithMany().HasForeignKey(v => v.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(v => v.Customer).WithMany(c => c.Vehicles).HasForeignKey(v => v.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        // RepairOrder - tenant filter
        modelBuilder.Entity<RepairOrder>(e =>
        {
            e.HasQueryFilter(r => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || r.TenantId == _tenantContext.TenantId);
            e.HasIndex(r => r.TenantId);
            e.HasIndex(r => r.Status);
            e.HasOne(r => r.Tenant).WithMany().HasForeignKey(r => r.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Branch).WithMany(b => b.RepairOrders).HasForeignKey(r => r.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Customer).WithMany(c => c.RepairOrders).HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Vehicle).WithMany(v => v.RepairOrders).HasForeignKey(r => r.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Appointment).WithOne(a => a.RepairOrder).HasForeignKey<RepairOrder>(r => r.AppointmentId).OnDelete(DeleteBehavior.SetNull);
            e.Property(r => r.Status).HasConversion<int>();
        });

        // RepairOrderItem
        modelBuilder.Entity<RepairOrderItem>(e =>
        {
            e.HasOne(i => i.RepairOrder).WithMany(r => r.Items).HasForeignKey(i => i.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.Part).WithMany(p => p.RepairOrderItems).HasForeignKey(i => i.PartId).OnDelete(DeleteBehavior.SetNull);
            e.Property(i => i.Type).HasConversion<int>();
        });

        // RepairOrderStatusHistory
        modelBuilder.Entity<RepairOrderStatusHistory>(e =>
        {
            e.HasOne(h => h.RepairOrder).WithMany(r => r.StatusHistory).HasForeignKey(h => h.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
            e.Property(h => h.FromStatus).HasConversion<int>();
            e.Property(h => h.ToStatus).HasConversion<int>();
        });

        // RepairOrderAssignment
        modelBuilder.Entity<RepairOrderAssignment>(e =>
        {
            e.HasOne(a => a.RepairOrder).WithMany(r => r.Assignments).HasForeignKey(a => a.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Technician).WithMany().HasForeignKey(a => a.TechnicianId).OnDelete(DeleteBehavior.Restrict);
        });

        // Part - tenant filter
        modelBuilder.Entity<Part>(e =>
        {
            e.HasQueryFilter(p => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || p.TenantId == _tenantContext.TenantId);
            e.HasIndex(p => p.TenantId);
            e.HasIndex(p => new { p.TenantId, p.Code }).IsUnique();
            e.HasOne(p => p.Tenant).WithMany().HasForeignKey(p => p.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        // StockTransaction
        modelBuilder.Entity<StockTransaction>(e =>
        {
            e.HasIndex(s => s.BranchId);
            e.HasIndex(s => s.PartId);
            e.HasOne(s => s.Part).WithMany(p => p.StockTransactions).HasForeignKey(s => s.PartId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(s => s.Branch).WithMany(b => b.StockTransactions).HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.Property(s => s.Type).HasConversion<int>();
        });

        // BranchStock
        modelBuilder.Entity<BranchStock>(e =>
        {
            e.HasIndex(bs => new { bs.PartId, bs.BranchId }).IsUnique();
            e.HasOne(bs => bs.Part).WithMany(p => p.BranchStocks).HasForeignKey(bs => bs.PartId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(bs => bs.Branch).WithMany(b => b.BranchStocks).HasForeignKey(bs => bs.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        // Invoice - tenant filter
        modelBuilder.Entity<Invoice>(e =>
        {
            e.HasQueryFilter(i => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || i.TenantId == _tenantContext.TenantId);
            e.HasIndex(i => i.TenantId);
            e.HasIndex(i => new { i.TenantId, i.InvoiceNumber }).IsUnique();
            e.HasIndex(i => i.RepairOrderId).IsUnique();
            e.HasOne(i => i.Tenant).WithMany().HasForeignKey(i => i.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(i => i.RepairOrder).WithOne(r => r.Invoice).HasForeignKey<Invoice>(i => i.RepairOrderId).OnDelete(DeleteBehavior.Restrict);
            e.Property(i => i.Status).HasConversion<int>();
        });

        // Payment
        modelBuilder.Entity<Payment>(e =>
        {
            e.HasOne(p => p.Invoice).WithMany(i => i.Payments).HasForeignKey(p => p.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            e.Property(p => p.PaymentMethod).HasConversion<int>();
        });

        // Photo - tenant filter
        modelBuilder.Entity<Photo>(e =>
        {
            e.HasQueryFilter(p => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || p.TenantId == _tenantContext.TenantId);
            e.HasIndex(p => p.TenantId);
            e.HasOne(p => p.Tenant).WithMany().HasForeignKey(p => p.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.RepairOrder).WithMany(r => r.Photos).HasForeignKey(p => p.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
            e.Property(p => p.Type).HasConversion<int>();
        });

        // Appointment - tenant filter
        modelBuilder.Entity<Appointment>(e =>
        {
            e.HasQueryFilter(a => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || a.TenantId == _tenantContext.TenantId);
            e.HasIndex(a => a.TenantId);
            e.HasIndex(a => new { a.BranchId, a.ScheduledDate });
            e.HasOne(a => a.Tenant).WithMany().HasForeignKey(a => a.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Branch).WithMany().HasForeignKey(a => a.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Customer).WithMany().HasForeignKey(a => a.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Vehicle).WithMany().HasForeignKey(a => a.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.Property(a => a.Status).HasConversion<int>();
        });

        // AppointmentSlot - tenant filter
        modelBuilder.Entity<AppointmentSlot>(e =>
        {
            e.HasQueryFilter(s => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || s.TenantId == _tenantContext.TenantId);
            e.HasIndex(s => s.TenantId);
            e.HasOne(s => s.Tenant).WithMany().HasForeignKey(s => s.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(s => s.Branch).WithMany().HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        // ZaloOaConfig - tenant filter
        modelBuilder.Entity<ZaloOaConfig>(e =>
        {
            e.HasQueryFilter(z => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || z.TenantId == _tenantContext.TenantId);
            e.HasIndex(z => z.TenantId).IsUnique();
            e.HasOne(z => z.Tenant).WithMany().HasForeignKey(z => z.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        // ZaloMessageLog - tenant filter
        modelBuilder.Entity<ZaloMessageLog>(e =>
        {
            e.HasQueryFilter(z => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || z.TenantId == _tenantContext.TenantId);
            e.HasIndex(z => z.TenantId);
            e.HasOne(z => z.Tenant).WithMany().HasForeignKey(z => z.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(z => z.Customer).WithMany().HasForeignKey(z => z.CustomerId).OnDelete(DeleteBehavior.SetNull);
            e.Property(z => z.Status).HasConversion<int>();
        });

        // MaintenanceRule - tenant filter
        modelBuilder.Entity<MaintenanceRule>(e =>
        {
            e.HasQueryFilter(m => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || m.TenantId == _tenantContext.TenantId);
            e.HasIndex(m => m.TenantId);
            e.HasOne(m => m.Tenant).WithMany().HasForeignKey(m => m.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        // ReminderLog - tenant filter
        modelBuilder.Entity<ReminderLog>(e =>
        {
            e.HasQueryFilter(r => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || r.TenantId == _tenantContext.TenantId);
            e.HasIndex(r => r.TenantId);
            e.HasIndex(r => new { r.VehicleId, r.RuleId, r.SentAt });
            e.HasOne(r => r.Tenant).WithMany().HasForeignKey(r => r.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Vehicle).WithMany().HasForeignKey(r => r.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Rule).WithMany().HasForeignKey(r => r.RuleId).OnDelete(DeleteBehavior.Restrict);
        });

        // SubscriptionPlan
        modelBuilder.Entity<SubscriptionPlan>(e =>
        {
            e.HasIndex(p => p.Name).IsUnique();
        });

        // TenantSubscription
        modelBuilder.Entity<TenantSubscription>(e =>
        {
            e.HasIndex(ts => ts.TenantId).IsUnique();
            e.HasOne(ts => ts.Tenant).WithOne(t => t.Subscription).HasForeignKey<TenantSubscription>(ts => ts.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(ts => ts.Plan).WithMany(p => p.TenantSubscriptions).HasForeignKey(ts => ts.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.Property(ts => ts.Status).HasConversion<int>();
        });

        // UsageMetric
        modelBuilder.Entity<UsageMetric>(e =>
        {
            e.HasIndex(u => new { u.TenantId, u.MetricType, u.RecordedAt });
            e.HasOne(u => u.Tenant).WithMany().HasForeignKey(u => u.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        // PlatformInvoice
        modelBuilder.Entity<PlatformInvoice>(e =>
        {
            e.HasIndex(p => p.TenantId);
            e.HasOne(p => p.Tenant).WithMany().HasForeignKey(p => p.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.Property(p => p.Status).HasConversion<int>();
        });

        // PaymentPlan - tenant filter
        modelBuilder.Entity<PaymentPlan>(e =>
        {
            e.HasQueryFilter(p => _tenantContext == null || !_tenantContext.IsAuthenticated || _tenantContext.IsPlatformAdmin || p.TenantId == _tenantContext.TenantId);
            e.HasIndex(p => p.TenantId);
            e.HasOne(p => p.Tenant).WithMany().HasForeignKey(p => p.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Customer).WithMany().HasForeignKey(p => p.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Invoice).WithMany().HasForeignKey(p => p.InvoiceId).OnDelete(DeleteBehavior.Restrict);
            e.Property(p => p.Status).HasConversion<int>();
        });

        // PaymentPlanInstallment
        modelBuilder.Entity<PaymentPlanInstallment>(e =>
        {
            e.HasOne(i => i.PaymentPlan).WithMany(p => p.Installments).HasForeignKey(i => i.PaymentPlanId).OnDelete(DeleteBehavior.Cascade);
            e.Property(i => i.Status).HasConversion<int>();
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is BaseEntity && (e.State == EntityState.Added || e.State == EntityState.Modified));

        foreach (var entry in entries)
        {
            var entity = (BaseEntity)entry.Entity;
            entity.UpdatedAt = DateTime.UtcNow;
            if (entry.State == EntityState.Added)
                entity.CreatedAt = DateTime.UtcNow;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
