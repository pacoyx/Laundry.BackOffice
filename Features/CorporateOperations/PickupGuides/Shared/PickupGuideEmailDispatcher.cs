using System.Net.Mail;
using Microsoft.EntityFrameworkCore;

internal static class PickupGuideEmailDispatcher
{
    public static async Task SendReceiptEmailAsync(
        PickupGuide guide,
        byte[] pdfBytes,
        string attachmentFileName,
        string actionVerb,
        RecepcionDbContext db,
        IEmailService emailService,
        DateTime now)
    {
        try
        {
            var recipients = await db.CustomerContacts
                .Where(c => c.CustomerId == guide.CustomerId && c.ReceivePickupGuideEmails && c.Email != null && c.Email != "")
                .Select(c => c.Email!)
                .ToListAsync();

            if (recipients.Count == 0)
            {
                guide.EmailDeliveryStatus = PickupGuideEmailStatus.Failed;
                guide.LastEmailError = "Sin destinatarios configurados (ningún contacto del cliente tiene ReceivePickupGuideEmails activo).";
                return;
            }

            var companyCopy = await GetCompanyCopyAddressAsync(db, recipients);

            var message = new EmailMessage(
                recipients,
                $"Constancia de Recojo - {guide.GuideNumber}",
                $"<p>{actionVerb} la constancia de recojo <strong>{guide.GuideNumber}</strong>.</p>",
                new[] { new EmailAttachment(attachmentFileName, pdfBytes, "application/pdf") },
                companyCopy is null ? null : new[] { companyCopy }
            );

            await emailService.SendAsync(message, EmailOperationCodes.CorporateOperations);

            guide.EmailDeliveryStatus = PickupGuideEmailStatus.Sent;
            guide.EmailSentAt = now;
            guide.LastEmailError = null;
        }
        catch (Exception ex)
        {
            guide.EmailDeliveryStatus = PickupGuideEmailStatus.Failed;
            guide.LastEmailError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
        }
    }

    /// <summary>
    /// Copia oculta (BCC) al correo de la empresa (Companies.Email de la empresa activa, mismo criterio que
    /// CompanyProfileService). Null si no tiene correo, si no es válido o si ya es uno de los destinatarios.
    /// </summary>
    private static async Task<string?> GetCompanyCopyAddressAsync(RecepcionDbContext db, List<string> recipients)
    {
        var email = (await db.Companies
            .AsNoTracking()
            .Where(c => c.Status == "A")
            .OrderBy(c => c.Id)
            .Select(c => c.Email)
            .FirstOrDefaultAsync())?.Trim();

        if (string.IsNullOrWhiteSpace(email) || !MailAddress.TryCreate(email, out _))
        {
            return null;
        }

        return recipients.Any(r => string.Equals(r.Trim(), email, StringComparison.OrdinalIgnoreCase)) ? null : email;
    }
}
