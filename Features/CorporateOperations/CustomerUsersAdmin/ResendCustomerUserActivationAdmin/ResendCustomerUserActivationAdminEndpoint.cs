using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

public static class ResendCustomerUserActivationAdminEndpoint
{
    public static void MapResendCustomerUserActivationAdmin(this IEndpointRouteBuilder app)
    {
        app.MapPost("/{id:long}/resend-activation", async (
            long id,
            ClaimsPrincipal principal,
            RecepcionDbContext db,
            IOptions<CustomerPortalSettings> portalSettings,
            IEmailService emailService,
            IAppLogger<string> logger) =>
        {
            // Sin filtro por CustomerId: lo llama el staff interno, no un admin del portal de clientes.
            var user = await db.CustomerUsers.FirstOrDefaultAsync(x => x.Id == id);
            if (user is null)
            {
                return Results.NotFound(new[] { "Usuario del portal no encontrado." });
            }

            if (!CustomerUserAccountHelper.IsPending(user))
            {
                return Results.BadRequest(new[] { "Solo se puede reenviar la activación a usuarios pendientes de activar su cuenta." });
            }

            var token = await CustomerUserAccountHelper.IssueTokenAsync(db, user.Id, CustomerUserTokenPurpose.Activation);
            await db.SaveChangesAsync();

            var activationUrl = CustomerUserAccountHelper.BuildActivationUrl(portalSettings.Value, token.Token);
            var operador = CustomerUserAccountHelper.DescribeInternalUser(principal);

            // El envío de correo es best effort: el operador siempre recibe la URL para compartirla por otro canal.
            var emailSent = false;
            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                try
                {
                    await emailService.SendAsync(
                        CustomerUserAccountHelper.BuildActivationEmail(user, activationUrl),
                        EmailOperationCodes.CorporateOperations);
                    emailSent = true;
                }
                catch (Exception ex)
                {
                    logger.LogError("No se pudo enviar el correo de activación al usuario del portal {0}: {1}", user.UserName, ex.Message);
                }
            }

            logger.LogInformacion("Activación del portal reenviada para el usuario {0} (id {1}, cliente {2}) por el usuario interno {3}. Correo enviado: {4}",
                user.UserName, user.Id, user.CustomerId, operador, emailSent);

            return Results.Ok(new ApiResponse<ResendCustomerUserActivationAdminResponse>
            {
                Success = true,
                Message = emailSent
                    ? $"Se generó un nuevo enlace de activación y se envió al correo {user.Email}."
                    : "Se generó un nuevo enlace de activación, pero no se pudo enviar el correo. Comparta el enlace manualmente.",
                StatusCode = StatusCodes.Status200OK,
                Data = new ResendCustomerUserActivationAdminResponse(user.Id, user.UserName, user.Email, activationUrl, emailSent)
            });
        })
        .WithName("ResendCustomerUserActivationAdmin")
        .Produces<ApiResponse<ResendCustomerUserActivationAdminResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .RequirePermission(PermissionCodes.CorporateOperations);
    }
}
