namespace GarageManagement.Domain.Enums;

public enum RepairOrderItemType
{
    Part = 0,
    Labor = 1
}

public enum StockTransactionType
{
    In = 0,
    Out = 1
}

public enum InvoiceStatus
{
    Draft = 0,
    Issued = 1,
    Paid = 2,
    Partial = 3
}

public enum PhotoType
{
    Before = 0,
    After = 1,
    Inspection = 2
}

public enum PaymentMethod
{
    Cash = 0,
    BankTransfer = 1,
    Card = 2,
    Other = 3
}

public enum AppointmentStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2,
    CheckedIn = 3,
    Completed = 4
}

public enum ZaloMessageStatus
{
    Queued = 0,
    Sent = 1,
    Failed = 2
}

public enum SubscriptionStatus
{
    Trial = 0,
    Active = 1,
    Suspended = 2,
    Cancelled = 3
}

public enum PlatformInvoiceStatus
{
    Draft = 0,
    Sent = 1,
    Paid = 2
}

public enum PaymentPlanStatus
{
    Active = 0,
    Completed = 1,
    Defaulted = 2
}

public enum InstallmentStatus
{
    Pending = 0,
    Paid = 1,
    Overdue = 2
}

public enum TenantStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2
}

