using Microsoft.AspNetCore.Mvc;

public static class CheckDuplicatePurchaseInvoiceEndpoint
{
    /// <summary>
    /// GET /api/purchase-invoice/duplicate?supplierId=&amp;invoiceType=&amp;invoiceSerie=&amp;invoiceNumber=
    /// Devuelve la factura ya registrada (no anulada) con esos datos, o Data = null si no existe.
    /// </summary>
    public static void MapCheckDuplicatePurchaseInvoice(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/duplicate", async (
            [FromQuery] int supplierId,
            [FromQuery] string invoiceType,
            [FromQuery] string invoiceSerie,
            [FromQuery] string invoiceNumber,
            RecepcionDbContext context) =>
        {
            var duplicate = await PurchaseInvoiceDuplicateRules.FindDuplicateAsync(
                context, supplierId, invoiceType, invoiceSerie, invoiceNumber);

            return Results.Ok(new ApiResponse<PurchaseInvoiceDuplicateDto?>
            {
                Success = true,
                Data = duplicate,
                Message = duplicate == null ? "No duplicate found." : "Duplicate purchase invoice found."
            });
        })
        .WithName("CheckDuplicatePurchaseInvoice")
        .Produces<PurchaseInvoiceDuplicateDto>(StatusCodes.Status200OK)
        .WithTags("Purchase Invoice");
    }
}
