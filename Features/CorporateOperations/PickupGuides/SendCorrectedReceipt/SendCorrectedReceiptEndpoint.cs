using Microsoft.EntityFrameworkCore;

// Regenera la constancia PDF (con las revisiones y sus fotos) y la envía al cliente como
// "constancia corregida". El frontend lo llama tras registrar una revisión y subir sus fotos
// sobre una guía en estado Collected o Processed.
public static class SendCorrectedReceiptEndpoint
{
    public static void MapSendCorrectedReceipt(this IEndpointRouteBuilder app)
    {
        app.MapPost("/{id:long}/corrected-receipt", async (
            long id,
            RecepcionDbContext db,
            IPickupGuideReceiptPdfService pdfService,
            IFileStorageService storage,
            IEmailService emailService) =>
        {
            var guide = await db.PickupGuides.FirstOrDefaultAsync(x => x.Id == id);
            if (guide is null)
            {
                return Results.NotFound("Guía no encontrada.");
            }

            if (guide.Status is not (PickupGuideStatus.Collected or PickupGuideStatus.Processed))
            {
                return Results.BadRequest(new[] { $"Solo se envía constancia corregida para guías Recolectadas o Procesadas. Estado actual: '{guide.Status}'." });
            }

            guide.EmailRetryCount += 1;
            await PickupGuideReceiptGenerator.GenerateAndSendAsync(id, guide, db, pdfService, storage, emailService, isCorrection: true);

            var success = guide.EmailDeliveryStatus == PickupGuideEmailStatus.Sent;

            return Results.Ok(new ApiResponse<object>
            {
                Success = success,
                Message = success
                    ? "Constancia corregida enviada al cliente."
                    : $"La revisión se registró, pero no se pudo enviar la constancia corregida: {guide.LastEmailError}",
                StatusCode = StatusCodes.Status200OK,
                Data = new { guide.Id, guide.EmailDeliveryStatus, guide.LastEmailError }
            });
        })
        .WithName("SendCorrectedPickupGuideReceipt")
        .Produces<ApiResponse<object>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound);
    }
}
