using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Pago automático de las compras al contado: al registrar la factura se crea un pago por el total,
/// con la fecha de emisión y el medio de pago elegido en la ventana de registro.
/// </summary>
public static class PurchaseInvoiceCashPayment
{
    public const string CashTypePayment = "CO";

    /// <summary>Marca del pago automático; permite reconocerlo al anular la compra.</summary>
    public const string AutoPaymentObservation = "Pago automático (compra al contado)";

    public static bool IsCash(string? typePayment) =>
        string.Equals(typePayment?.Trim(), CashTypePayment, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Traduce el código del combo "Medio Pago" de la ventana de compras (EF, TR, QR) al medio de pago
    /// de la tabla PaymentMethods que usan los pagos. Devuelve null si no hay uno activo equivalente.
    /// </summary>
    public static async Task<int?> ResolvePaymentMethodIdAsync(RecepcionDbContext context, string? purchasePaymentCode)
    {
        var methods = await context.PaymentMethods
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync();

        var normalized = methods.Select(m => (m.Id, Name: Normalize(m.Name))).ToList();

        int? FirstWhere(Func<string, bool> predicate) =>
            normalized.Where(m => predicate(m.Name)).Select(m => (int?)m.Id).FirstOrDefault();

        return (purchasePaymentCode?.Trim().ToUpperInvariant()) switch
        {
            "EF" => FirstWhere(n => n == "efectivo") ?? FirstWhere(n => n.StartsWith("efectivo")),
            "TR" => FirstWhere(n => n == "transferencia") ?? FirstWhere(n => n.StartsWith("transferencia")),
            "QR" => FirstWhere(n => n.Contains("qr")) ?? FirstWhere(n => n.Contains("yape") || n.Contains("plin")),
            _ => null
        };
    }

    public static PurchaseInvoicePayment BuildPayment(PurchaseInvoice invoice, int paymentMethodId, DateTime invoiceIssueDate) => new()
    {
        PurchaseInvoiceId = invoice.Id,
        PaymentMethodId = paymentMethodId,
        // Misma conversión que el registro manual de pagos, para que la fecha se vea igual que la emisión.
        PaymentDate = invoiceIssueDate.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(invoiceIssueDate, DateTimeKind.Utc)
            : invoiceIssueDate.ToUniversalTime(),
        Amount = invoice.Total,
        Observation = AutoPaymentObservation
    };

    private static string Normalize(string value)
    {
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }
        return builder.ToString();
    }
}

public class PurchaseInvoicePaymentException : Exception
{
    public PurchaseInvoicePaymentException(string message) : base(message) { }
}
