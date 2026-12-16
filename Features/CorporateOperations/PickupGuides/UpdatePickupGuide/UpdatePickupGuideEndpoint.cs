using FluentValidation;
using Microsoft.EntityFrameworkCore;

public static class UpdatePickupGuideEndpoint
{
    public static void MapUpdatePickupGuide(this IEndpointRouteBuilder app)
    {
        app.MapPut("/{id:long}", async (
            long id,
            UpdatePickupGuideRequest request,
            IValidator<UpdatePickupGuideRequest> validator,
            RecepcionDbContext db) => await ExecuteAsync(id, request, validator, db))
        .WithName("UpdatePickupGuide")
        .Produces<ApiResponse<PickupGuideResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound);
    }

    internal static async Task<IResult> ExecuteAsync(
        long id,
        UpdatePickupGuideRequest request,
        IValidator<UpdatePickupGuideRequest> validator,
        RecepcionDbContext db,
        Func<PickupGuide, IResult?>? additionalGuard = null,
        bool applyCustomerSiteRules = false)
    {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));
            }

            var guide = await db.PickupGuides
                .Include(x => x.Customer).ThenInclude(c => c.BillingProfile)
                .Include(x => x.Details)
                .Include(x => x.Employee)
                .Include(x => x.Vehicle)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (guide is null)
            {
                return Results.NotFound("Guía no encontrada.");
            }

            // Solo en Draft: desde Collected el cliente ya tiene la constancia, y cualquier cambio de
            // cantidades debe pasar por una revisión (queda trazado y se envía constancia corregida).
            if (guide.Status != PickupGuideStatus.Draft)
            {
                return Results.BadRequest(new[] { $"Solo se pueden editar guías en estado Borrador. Para corregir cantidades registre una revisión. Estado actual: '{guide.Status}'." });
            }

            var guardResult = additionalGuard?.Invoke(guide);
            if (guardResult is not null)
            {
                return guardResult;
            }

            // Sede/área: solo el canal móvil (PickupMobile) aplica las reglas y actualiza la selección,
            // siempre contra el cliente actual de la guía. Desde Backoffice se conservan los valores existentes.
            CustomerSiteSelectionRules.Result? siteSelection = null;
            if (applyCustomerSiteRules)
            {
                siteSelection = await CustomerSiteSelectionRules.ResolveAsync(db, guide.CustomerId, request.CustomerSiteId, request.CustomerAreaId);
                if (siteSelection.Error is not null)
                {
                    return Results.BadRequest(new[] { siteSelection.Error });
                }
            }

            var branchExists = await db.BranchSales.AnyAsync(x => x.Id == request.BranchSalesId);
            if (!branchExists)
            {
                return Results.BadRequest(new[] { "Sucursal no encontrada." });
            }

            if (request.EmployeeId.HasValue)
            {
                var employeeExists = await db.Employees.AnyAsync(x => x.Id == request.EmployeeId.Value && x.IsActive);
                if (!employeeExists)
                {
                    return Results.BadRequest(new[] { "Empleado no encontrado o inactivo." });
                }
            }

            if (request.VehicleId.HasValue)
            {
                var vehicleExists = await db.Vehicles.AnyAsync(x => x.Id == request.VehicleId.Value && x.IsActive);
                if (!vehicleExists)
                {
                    return Results.BadRequest(new[] { "Vehículo no encontrado o inactivo." });
                }
            }

            // Los precios se recalculan contra la tarifa ya congelada en la guía (CustomerPriceListId),
            // no contra la tarifa activa actual del cliente, para preservar el histórico.
            var priceList = await db.CustomerPriceLists
                .Include(x => x.Details).ThenInclude(d => d.ServiceItem)
                .FirstAsync(x => x.Id == guide.CustomerPriceListId);

            var newDetails = new List<PickupGuideDetail>();
            foreach (var detailRequest in request.Details)
            {
                var priceDetail = priceList.Details.FirstOrDefault(d => d.ServiceItemId == detailRequest.ServiceItemId);
                if (priceDetail is null)
                {
                    return Results.BadRequest(new[] { $"El servicio '{detailRequest.ServiceItemId}' no está tarifado para este cliente." });
                }

                var isPricedByWeight = priceDetail.ServiceItem.IsPeso == "S";
                if (isPricedByWeight)
                {
                    if (!detailRequest.Weight.HasValue || detailRequest.Weight.Value <= 0)
                    {
                        return Results.BadRequest(new[] { $"El servicio '{priceDetail.ServiceItem.Name}' se cobra por peso; debe indicar el peso." });
                    }
                }
                else if (detailRequest.Quantity <= 0)
                {
                    return Results.BadRequest(new[] { $"El servicio '{priceDetail.ServiceItem.Name}' se cobra por cantidad; debe indicar la cantidad." });
                }

                var basis = isPricedByWeight ? detailRequest.Weight!.Value : detailRequest.Quantity;

                newDetails.Add(new PickupGuideDetail
                {
                    ServiceItemId = detailRequest.ServiceItemId,
                    Quantity = detailRequest.Quantity,
                    Weight = detailRequest.Weight,
                    UnitPrice = priceDetail.UnitPrice,
                    Total = basis * priceDetail.UnitPrice,
                    Observation = detailRequest.Observation
                });
            }

            guide.BranchSalesId = request.BranchSalesId;
            guide.PickupDate = request.PickupDate;
            guide.Observation = request.Observation;
            guide.EmployeeId = request.EmployeeId;
            guide.VehicleId = request.VehicleId;

            if (siteSelection is not null)
            {
                guide.CustomerSiteId = siteSelection.CustomerSiteId;
                guide.CustomerAreaId = siteSelection.CustomerAreaId;
            }

            db.PickupGuideDetails.RemoveRange(guide.Details);
            guide.Details = newDetails;
            guide.TotalAmount = newDetails.Sum(d => d.Total);
            guide.UpdatedAt = TimeZoneInfo.ConvertTime(DateTime.Now, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));

            await db.SaveChangesAsync();

            await db.Entry(guide).Reference(x => x.Employee).LoadAsync();
            await db.Entry(guide).Reference(x => x.Vehicle).LoadAsync();
            await db.Entry(guide).Reference(x => x.CustomerSite).LoadAsync();
            await db.Entry(guide).Reference(x => x.CustomerArea).LoadAsync();

            await db.Entry(guide).Collection(x => x.Details).Query()
                .Include(x => x.ServiceItem)
                .LoadAsync();

            return Results.Ok(new ApiResponse<PickupGuideResponse>
            {
                Success = true,
                Message = "Guía de recojo actualizada correctamente.",
                StatusCode = StatusCodes.Status200OK,
                Data = PickupGuidesEndpoints.ToResponse(guide)
            });
    }
}
