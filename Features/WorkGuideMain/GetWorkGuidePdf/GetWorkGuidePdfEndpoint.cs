using DexterCompany.Models;

public static class GetWorkGuidePdfEndpoint
{
    public static void MapGetWorkGuidePdf(this IEndpointRouteBuilder app)
    {
        // GET /api/workGuideMain/{id}/pdf -> ticket de la guia (mismo formato que el impreso) + fotos anexas
        app.MapGet("/{id:int}/pdf", async (
            int id,
            IWorkGuidePdfService pdfService,
            CancellationToken cancellationToken) =>
        {
            var result = await pdfService.GenerateAsync(id, cancellationToken);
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

            return Results.File(result.Content, "application/pdf", result.FileName);
        })
        .WithName("GetWorkGuidePdf")
        .Produces(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .RequirePermission(PermissionCodes.ReceptionEmision);
    }
}
