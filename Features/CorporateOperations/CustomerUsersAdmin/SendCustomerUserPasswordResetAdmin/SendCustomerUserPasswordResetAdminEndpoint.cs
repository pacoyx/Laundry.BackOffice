using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

public static class SendCustomerUserPasswordResetAdminEndpoint
{
    public static void MapSendCustomerUserPasswordResetAdmin(this IEndpointRouteBuilder app)
    {
        app.MapPost("/{id:long}/send-password-reset", async (
            long id,
            ClaimsPrincipal principal,
            RecepcionDbContext db,
            IOptions<CustomerPortalSettings> portalSettings,
            IEmailService emailService,
            IAppLogger<string> logger) =>
        {
            var user = await db.CustomerUsers.FirstOrDefaultAsync(x => x.Id == id);
            if (user is null)
            {
                return Results.NotFound(new[] { "Usuario del portal no encontrado." });
            }

            if (!user.IsActive)
            {
                return Results.BadRequest(new[] { "Solo se puede enviar el correo de restablecimiento a usuarios activos." });
            }

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                return Results.BadRequest(new[] { "El usuario no tiene un correo registrado." });
            }

            // Mismo flujo que ForgotPassword: token PasswordReset + misma plantilla de correo.
            var token = await CustomerUserAccountHelper.IssueTokenAsync(db, user.Id, CustomerUserTokenPurpose.PasswordReset);
            await db.SaveChangesAsync();

            var resetUrl = CustomerUserAccountHelper.BuildPasswordResetUrl(portalSettings.Value, token.Token);
            var operador = CustomerUserAccountHelper.DescribeInternalUser(principal);

            try
            {
                await emailService.SendAsync(
                    CustomerUserAccountHelper.BuildPasswordResetEmail(user, resetUrl),
                    EmailOperationCodes.CorporateOperations);
            }
            catch (Exception ex)
            {
                logger.LogError("No se pudo enviar el correo de restablecimiento al usuario del portal {0} (solicitado por {1}): {2}",
                    user.UserName, operador, ex.Message);
                return Results.Json(
                    new[] { $"No se pudo enviar el correo de restablecimiento: {ex.Message}" },
                    statusCode: StatusCodes.Status500InternalServerError);
            }

            logger.LogInformacion("Correo de restablecimiento de contraseña enviado al usuario del portal {0} (id {1}, cliente {2}) por el usuario interno {3}.",
                user.UserName, user.Id, user.CustomerId, operador);

            return Results.Ok(new ApiResponse<SendCustomerUserPasswordResetAdminResponse>
            {
                Success = true,
                Message = $"Se envió el correo de restablecimiento de contraseña a {user.Email}.",
                StatusCode = StatusCodes.Status200OK,
                Data = new SendCustomerUserPasswordResetAdminResponse(user.Id, user.UserName, user.Email)
            });
        })
        .WithName("SendCustomerUserPasswordResetAdmin")
        .Produces<ApiResponse<SendCustomerUserPasswordResetAdminResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status500InternalServerError)
        .RequirePermission(PermissionCodes.CorporateOperations);
    }
}
