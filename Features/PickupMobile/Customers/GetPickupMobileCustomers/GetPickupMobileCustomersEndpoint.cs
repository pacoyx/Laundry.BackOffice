using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetPickupMobileCustomersEndpoint
{
    public static void MapGetPickupMobileCustomers(this IEndpointRouteBuilder app)
    {
        // Sin límite de resultados: los clientes empresa son pocos y la app los carga todos
        // una vez para mostrarlos como combo. "search" se mantiene opcional por compatibilidad.
        app.MapGet("/customers", async ([FromQuery] string? search, RecepcionDbContext db) =>
        {
            // Las guías de recojo son solo para clientes empresa (corporativos con tarifa).
            var query = db.Customers
                .AsNoTracking()
                .Where(x => x.IsActive && x.CustomerType == CustomerType.Company);

            var term = search?.Trim();
            if (!string.IsNullOrWhiteSpace(term))
            {
                query = query.Where(x =>
                    x.FirtsName.Contains(term) ||
                    (x.LastName != null && x.LastName.Contains(term)) ||
                    (x.InternalCode != null && x.InternalCode.Contains(term)) ||
                    (x.BillingProfile != null && (
                        x.BillingProfile.BusinessName.Contains(term) ||
                        (x.BillingProfile.CommercialName != null && x.BillingProfile.CommercialName.Contains(term)) ||
                        x.BillingProfile.TaxId.Contains(term))));
            }

            var customers = await query
                .Select(x => new
                {
                    x.Id,
                    x.FirtsName,
                    x.LastName,
                    BusinessName = x.BillingProfile != null ? x.BillingProfile.BusinessName : null
                })
                .ToListAsync();

            var response = customers
                .Select(c => new PickupMobileCustomerLookupDto(
                    c.Id,
                    !string.IsNullOrWhiteSpace(c.BusinessName) ? c.BusinessName : $"{c.FirtsName} {c.LastName}".Trim()))
                .OrderBy(c => c.BusinessName)
                .ToList();

            return Results.Ok(new ApiResponse<List<PickupMobileCustomerLookupDto>>
            {
                Success = true,
                Message = "Clientes disponibles para recojo.",
                StatusCode = StatusCodes.Status200OK,
                Data = response
            });
        })
        .WithName("GetPickupMobileCustomers")
        .Produces<ApiResponse<List<PickupMobileCustomerLookupDto>>>(StatusCodes.Status200OK);
    }
}
