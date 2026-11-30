using Microsoft.EntityFrameworkCore;

public static class GetPickupMobileCustomerSitesEndpoint
{
    public static void MapGetPickupMobileCustomerSites(this IEndpointRouteBuilder app)
    {
        app.MapGet("/customers/{customerId:int}/sites", async (int customerId, RecepcionDbContext db) =>
        {
            // Solo sedes activas con sus áreas activas: es lo que el chofer puede elegir al registrar la guía
            // (ver CustomerSiteSelectionRules). Lista vacía = el cliente no maneja sedes.
            var sites = await db.CustomerSites
                .AsNoTracking()
                .Where(x => x.CustomerId == customerId && x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => new PickupMobileCustomerSiteDto(
                    x.Id,
                    x.Name,
                    x.Areas.Where(a => a.IsActive)
                        .OrderBy(a => a.Name)
                        .Select(a => new PickupMobileCustomerAreaDto(a.Id, a.Name))
                        .ToList()))
                .ToListAsync();

            return Results.Ok(new ApiResponse<List<PickupMobileCustomerSiteDto>>
            {
                Success = true,
                Message = sites.Count > 0 ? "Sedes del cliente." : "El cliente no tiene sedes registradas.",
                StatusCode = StatusCodes.Status200OK,
                Data = sites
            });
        })
        .WithName("GetPickupMobileCustomerSites")
        .Produces<ApiResponse<List<PickupMobileCustomerSiteDto>>>(StatusCodes.Status200OK);
    }
}
