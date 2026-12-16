using Microsoft.EntityFrameworkCore;

// Genera la constancia PDF vigente de una guía de recojo (marca las anteriores como no vigentes)
// y la envía por correo al cliente. Se usa al pasar a Collected y al registrar una revisión
// sobre una guía ya Collected/Processed (constancia corregida). Un fallo no lanza excepción:
// queda trazado en EmailDeliveryStatus/LastEmailError.
internal static class PickupGuideReceiptGenerator
{
    public static async Task GenerateAndSendAsync(
        long guideId,
        PickupGuide guide,
        RecepcionDbContext db,
        IPickupGuideReceiptPdfService pdfService,
        IFileStorageService storage,
        IEmailService emailService,
        bool isCorrection)
    {
        var now = TimeZoneInfo.ConvertTime(DateTime.Now, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
        guide.LastEmailAttemptAt = now;

        var attachmentFileName = isCorrection
            ? $"constancia-{guide.GuideNumber}-corregida-{now:yyyyMMddHHmm}.pdf"
            : $"constancia-{guide.GuideNumber}.pdf";

        byte[] pdfBytes;
        try
        {
            pdfBytes = await pdfService.GenerateAsync(guideId, includePhysicalGuidePhotos: true);

            var existingCurrentPdfs = await db.PickupGuideAttachments
                .Where(x => x.PickupGuideId == guideId && x.AttachmentType == PickupGuideAttachmentType.Pdf && x.IsCurrent)
                .ToListAsync();
            foreach (var old in existingCurrentPdfs)
            {
                old.IsCurrent = false;
            }

            using var pdfStream = new MemoryStream(pdfBytes);
            var uploadResult = await storage.UploadAsync("PickupGuides", "Pdfs", guideId, attachmentFileName, "application/pdf", pdfStream);

            await db.PickupGuideAttachments.AddAsync(new PickupGuideAttachment
            {
                PickupGuideId = guideId,
                AttachmentType = PickupGuideAttachmentType.Pdf,
                OriginalFileName = attachmentFileName,
                StoredFileName = uploadResult.StoredFileName,
                FilePath = uploadResult.FilePath,
                ContentType = "application/pdf",
                FileSize = uploadResult.FileSize,
                IsCurrent = true,
                CreatedAt = now
            });
        }
        catch (Exception ex)
        {
            guide.EmailDeliveryStatus = PickupGuideEmailStatus.Failed;
            guide.LastEmailError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
            await db.SaveChangesAsync();
            return;
        }

        await PickupGuideEmailDispatcher.SendReceiptEmailAsync(
            guide, pdfBytes, attachmentFileName, "Se adjunta", db, emailService, now, isCorrection);

        await db.SaveChangesAsync();
    }
}
