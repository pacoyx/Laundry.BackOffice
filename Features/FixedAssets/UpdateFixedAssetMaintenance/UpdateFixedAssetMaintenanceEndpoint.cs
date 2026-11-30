using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

/// <summary>
/// Edita los datos básicos de un mantenimiento ya registrado (en curso o finalizado).
/// No modifica la parada del activo ni su estado.
/// </summary>
public static class UpdateFixedAssetMaintenanceEndpoint
{
    public static void MapUpdateFixedAssetMaintenance(this IEndpointRouteBuilder app)
    {
        app.MapPut("/maintenances/{maintenanceId:long}", async (
            long maintenanceId,
            UpdateFixedAssetMaintenanceRequest request,
            IValidator<UpdateFixedAssetMaintenanceRequest> validator,
            ClaimsPrincipal principal,
            RecepcionDbContext db,
            IAppLogger<string> logger) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));
            }

            var maintenance = await db.FixedAssetMaintenances
                .Include(m => m.FixedAsset)
                .Include(m => m.Attachments)
                .FirstOrDefaultAsync(m => m.Id == maintenanceId);
            if (maintenance is null)
            {
                return Results.NotFound("Mantenimiento no encontrado.");
            }

            if (maintenance.FixedAsset.Status is FixedAssetStatus.Disposed or FixedAssetStatus.Sold)
            {
                return Results.BadRequest(new[] { "No se puede editar el mantenimiento de un activo dado de baja o vendido." });
            }

            // La fecha de inicio no puede quedar después de las fechas de fin ya registradas.
            if (maintenance.ActualEndDate.HasValue && request.Date.Date > maintenance.ActualEndDate.Value.Date)
            {
                return Results.BadRequest(new[] { "La fecha del mantenimiento no puede ser posterior a su fecha de fin." });
            }

            if (!maintenance.ActualEndDate.HasValue && maintenance.EstimatedEndDate.HasValue
                && request.Date.Date > maintenance.EstimatedEndDate.Value.Date)
            {
                return Results.BadRequest(new[] { "La fecha del mantenimiento no puede ser posterior a su fecha fin estimada." });
            }

            logger.LogInformacion("FixedAssets: usuario {0} edita el mantenimiento {1} del activo {2}.",
                principal.GetUserId()?.ToString() ?? "?", maintenanceId, maintenance.FixedAssetId);

            maintenance.Date = request.Date;
            maintenance.Type = request.Type;
            maintenance.Description = request.Description.Trim();
            maintenance.Cost = request.Cost;
            maintenance.Observations = string.IsNullOrWhiteSpace(request.Observations) ? null : request.Observations.Trim();
            maintenance.NextMaintenanceDate = request.NextMaintenanceDate;
            maintenance.ServiceProvider = string.IsNullOrWhiteSpace(request.ServiceProvider) ? null : request.ServiceProvider.Trim();

            await db.SaveChangesAsync();

            return Results.Ok(new ApiResponse<FixedAssetMaintenanceResponse>
            {
                Success = true,
                Message = "Mantenimiento actualizado correctamente.",
                StatusCode = StatusCodes.Status200OK,
                Data = FixedAssetsEndpoints.ToMaintenanceResponse(maintenance)
            });
        })
        .WithName("UpdateFixedAssetMaintenance")
        .Produces<ApiResponse<FixedAssetMaintenanceResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound);
    }
}
