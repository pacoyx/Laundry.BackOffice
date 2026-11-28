using Microsoft.EntityFrameworkCore;

/// <summary>
/// Una factura de compra se considera duplicada si ya existe otra, no anulada, del mismo proveedor,
/// tipo de documento, serie y número. La serie se compara sin espacios ni mayúsculas/minúsculas y el
/// número sin ceros a la izquierda ("F001-123" = "f001-00000123").
/// </summary>
public static class PurchaseInvoiceDuplicateRules
{
    public static async Task<PurchaseInvoiceDuplicateDto?> FindDuplicateAsync(
        RecepcionDbContext context, int supplierId, string invoiceType, string invoiceSerie, string invoiceNumber)
    {
        var type = (invoiceType ?? string.Empty).Trim();
        var serie = NormalizeSerie(invoiceSerie);
        var number = NormalizeNumber(invoiceNumber);
        if (supplierId <= 0 || serie.Length == 0 || number.Length == 0)
        {
            return null;
        }

        var candidates = await context.PurchaseInvoices
            .AsNoTracking()
            .Where(p => p.SupplierId == supplierId
                && p.InvoiceType == type
                && p.PaymentStatus != PurchaseInvoiceStatus.Cancelled)
            .Select(p => new PurchaseInvoiceDuplicateDto
            {
                Id = p.Id,
                InvoiceType = p.InvoiceType,
                InvoiceSerie = p.InvoiceSerie,
                InvoiceNumber = p.InvoiceNumber,
                InvoiceIssueDate = p.InvoiceIssueDate,
                Total = p.Total,
                CurrencyId = p.CurrencyId,
            })
            .ToListAsync();

        return candidates.FirstOrDefault(p =>
            NormalizeSerie(p.InvoiceSerie) == serie && NormalizeNumber(p.InvoiceNumber) == number);
    }

    private static string NormalizeSerie(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();

    private static string NormalizeNumber(string? value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        var withoutZeros = trimmed.TrimStart('0');
        // "0" o "000" siguen siendo un número válido.
        return trimmed.Length > 0 && withoutZeros.Length == 0 ? "0" : withoutZeros.ToUpperInvariant();
    }
}

public record PurchaseInvoiceDuplicateDto
{
    public int Id { get; set; }
    public string InvoiceType { get; set; } = string.Empty;
    public string InvoiceSerie { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceIssueDate { get; set; }
    public decimal Total { get; set; }
    public string CurrencyId { get; set; } = string.Empty;
}

/// <summary>Se intentó grabar una factura de compra que ya está registrada.</summary>
public class DuplicatePurchaseInvoiceException : Exception
{
    public DuplicatePurchaseInvoiceException(string message) : base(message) { }
}
