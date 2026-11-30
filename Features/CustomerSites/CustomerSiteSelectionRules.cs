using Microsoft.EntityFrameworkCore;

// Reglas de selección de sede/área para guías de recojo creadas o editadas desde PickupMobile:
// - Si el cliente tiene sedes activas, la sede es obligatoria y debe ser del cliente y estar activa.
//   Si no tiene sedes activas, se guarda null (se ignora lo enviado).
// - Si la sede elegida tiene áreas activas, el área es obligatoria y debe ser de esa sede y estar activa.
//   Si no tiene áreas activas, se guarda null.
public static class CustomerSiteSelectionRules
{
    public record Result(string? Error, long? CustomerSiteId, long? CustomerAreaId);

    public static async Task<Result> ResolveAsync(RecepcionDbContext db, int customerId, long? customerSiteId, long? customerAreaId)
    {
        var activeSiteIds = await db.CustomerSites
            .AsNoTracking()
            .Where(x => x.CustomerId == customerId && x.IsActive)
            .Select(x => x.Id)
            .ToListAsync();

        if (activeSiteIds.Count == 0)
        {
            return new Result(null, null, null);
        }

        if (!customerSiteId.HasValue)
        {
            return new Result("Seleccione la sede del cliente.", null, null);
        }

        if (!activeSiteIds.Contains(customerSiteId.Value))
        {
            return new Result("La sede seleccionada no pertenece al cliente o está inactiva.", null, null);
        }

        var activeAreaIds = await db.CustomerAreas
            .AsNoTracking()
            .Where(x => x.CustomerSiteId == customerSiteId.Value && x.IsActive)
            .Select(x => x.Id)
            .ToListAsync();

        if (activeAreaIds.Count == 0)
        {
            return new Result(null, customerSiteId.Value, null);
        }

        if (!customerAreaId.HasValue)
        {
            return new Result("Seleccione el área.", null, null);
        }

        if (!activeAreaIds.Contains(customerAreaId.Value))
        {
            return new Result("El área seleccionada no pertenece a la sede o está inactiva.", null, null);
        }

        return new Result(null, customerSiteId.Value, customerAreaId.Value);
    }
}
