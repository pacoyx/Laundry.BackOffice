using DexterCompany.Models;

public static class GetWorkGuidePdfEndpoint
{
    public static void MapGetWorkGuidePdf(this IEndpointRouteBuilder app)
    {
        // GET /api/workGuideMain/{id}/pdf -> ticket de la guia (mismo formato que el impreso) + fotos anexas
        app.MapGet("/{id:int}/pdf", (int id, IWorkGuidePdfService pdfService, CancellationToken cancellationToken) =>
                GenerateAsync(id, WorkGuideDocumentFormat.Pdf, pdfService, cancellationToken))
            .WithName("GetWorkGuidePdf")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .RequirePermission(PermissionCodes.ReceptionEmision);

        // GET /api/workGuideMain/{id}/png -> el mismo documento como una sola imagen (para compartir por WhatsApp)
        app.MapGet("/{id:int}/png", (int id, IWorkGuidePdfService pdfService, CancellationToken cancellationToken) =>
                GenerateAsync(id, WorkGuideDocumentFormat.Png, pdfService, cancellationToken))
            .WithName("GetWorkGuidePng")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .RequirePermission(PermissionCodes.ReceptionEmision);
    }

    private static async Task<IResult> GenerateAsync(
        int id,
        WorkGuideDocumentFormat format,
        IWorkGuidePdfService pdfService,
        CancellationToken cancellationToken)
    {
        var result = await pdfService.GenerateAsync(id, format, cancellationToken);
        if (result is null)
        {
            return Results.NotFound(new ApiResponse<string>
            {
                Data = "",
                Message = "Guia no encontrada",
                Success = false,
                StatusCode = 404
            });
        }

        return Results.File(result.Content, result.ContentType, result.FileName);
    }
}
