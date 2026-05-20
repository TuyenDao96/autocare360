using GarageManagement.Application.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GarageManagement.Infrastructure.Services;

public class PdfService : IPdfService
{
    static PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateInvoicePdf(InvoicePdfData data)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(data.TenantName).Bold().FontSize(18);
                            c.Item().Text("INVOICE").FontSize(14).SemiBold();
                        });
                        row.ConstantItem(150).Column(c =>
                        {
                            c.Item().Text($"Invoice #: {data.InvoiceNumber}").Bold();
                            c.Item().Text($"Date: {data.IssuedAt:dd/MM/yyyy}");
                        });
                    });
                    col.Item().PaddingTop(5).LineHorizontal(1);
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    // Customer info
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Bill To:").SemiBold();
                            c.Item().Text(data.CustomerName);
                            c.Item().Text(data.CustomerPhone);
                        });
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Vehicle:").SemiBold();
                            c.Item().Text(data.VehiclePlate);
                            c.Item().Text(data.VehicleModel);
                        });
                    });

                    col.Item().PaddingTop(15).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(4);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(2);
                        });

                        // Header
                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Description").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Type").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Qty").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Unit Price").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Total").SemiBold();
                        });

                        foreach (var item in data.Items)
                        {
                            table.Cell().Padding(5).Text(item.Description);
                            table.Cell().Padding(5).Text(item.Type);
                            table.Cell().Padding(5).Text(item.Quantity.ToString("N0"));
                            table.Cell().Padding(5).Text(item.UnitPrice.ToString("N0"));
                            table.Cell().Padding(5).Text(item.Total.ToString("N0"));
                        }
                    });

                    col.Item().PaddingTop(10).AlignRight().Column(c =>
                    {
                        c.Item().Row(r =>
                        {
                            r.ConstantItem(150).Text("Total Amount:").SemiBold();
                            r.ConstantItem(100).AlignRight().Text(data.TotalAmount.ToString("N0") + " VND");
                        });
                        c.Item().Row(r =>
                        {
                            r.ConstantItem(150).Text("Paid:");
                            r.ConstantItem(100).AlignRight().Text(data.PaidAmount.ToString("N0") + " VND");
                        });
                        c.Item().Row(r =>
                        {
                            r.ConstantItem(150).Text("Balance Due:").Bold();
                            r.ConstantItem(100).AlignRight().Text(data.BalanceDue.ToString("N0") + " VND").Bold();
                        });
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }
}
