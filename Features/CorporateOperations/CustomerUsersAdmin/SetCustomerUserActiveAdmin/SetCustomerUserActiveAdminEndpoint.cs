using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

public static class SetCustomerUserActiveAdminEndpoint
{
    public static void MapSetCustomerUserActiveAdmin(this IEndpointRouteBuilder app)
    {
        app.MapPost("/{id:long}/activate", (long id, ClaimsPrincipal principal, RecepcionDbContext db, IAppLogger<string> logger)
                => SetActiveAsync(id, true, principal, db, logger))
            .WithName("ActivateCustomerUserAdmin")
            .Produces<ApiResponse<SetCustomerUserActiveAdminResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .RequirePermission(PermissionCodes.CorporateOperations);

        app.MapPost("/{id:long}/deactivate", (long id, ClaimsPrincipal principal, RecepcionDbContext db, IAppLogger<string> logger)
                => SetActiveAsync(id, false, principal, db, logger))
            .WithName("DeactivateCustomerUserAdmin")
            .Produces<ApiResponse<SetCustomerUserActiveAdminResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .RequirePermission(PermissionCodes.CorporateOperations);
    }

    private static async Task<IResult> SetActiveAsync(
        long id,
        bool activate,
        ClaimsPrincipal principal,
        RecepcionDbContext db,
        IAppLogger<string> logger)
    {
        // Sin filtro por CustomerId: lo llama el staff interno, no un admin del portal de clientes.
        var user = await db.CustomerUsers
            .Include(x => x.CustomerRole)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (user is null)
        {
            return Results.NotFound(new[] { "Usuario del portal no encontrado." });
        }

        // Un usuario Pendiente (sin contraseña) solo se activa con su enlace de activación.
        if (CustomerUserAccountHelper.IsPending(user))
        {
            return Results.BadRequest(new[] { "El usuario aún no activa su cuenta. Reenvíe el enlace de activación." });
        }

        if (user.IsActive == activate)
        {
            return Results.BadRequest(new[] { activate ? "El usuario ya se encuentra activo." : "El usuario ya se encuentra desactivado." });
        }

        if (!activate && await CustomerUserAccountHelper.WouldLeaveNoActiveAdministratorAsync(db, user))
        {
            return Results.BadRequest(new[] { CustomerUserAccountHelper.LastAdministratorMessage });
        }

        user.IsActive = activate;
        if (!activate)
        {
            user.RefreshToken = null;
        }
        await db.SaveChangesAsync();

        logger.LogInformacion("Usuario del portal {0} (id {1}, cliente {2}) {3} por el usuario interno {4}.",
            user.UserName, user.Id, user.CustomerId, activate ? "activado" : "desactivado",
            CustomerUserAccountHelper.DescribeInternalUser(principal));

        return Results.Ok(new ApiResponse<SetCustomerUserActiveAdminResponse>
        {
            Success = true,
            Message = activate ? "Usuario activado correctamente." : "Usuario desactivado correctamente.",
            StatusCode = StatusCodes.Status200OK,
            Data = new SetCustomerUserActiveAdminResponse(user.Id, user.UserName, user.IsActive, CustomerUserAccountHelper.GetStatus(user))
        });
    }
}
