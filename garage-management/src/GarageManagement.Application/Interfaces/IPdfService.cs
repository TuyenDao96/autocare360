namespace GarageManagement.Application.Interfaces;

public interface IPdfService
{
    byte[] GenerateInvoicePdf(InvoicePdfData data);
}

public record InvoicePdfData(
    string InvoiceNumber,
    DateTime IssuedAt,
    string TenantName,
    string CustomerName,
    string CustomerPhone,
    string VehiclePlate,
    string VehicleModel,
    List<InvoiceLineItem> Items,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal BalanceDue
);

public record InvoiceLineItem(string Description, string Type, decimal Quantity, decimal UnitPrice, decimal Total);
