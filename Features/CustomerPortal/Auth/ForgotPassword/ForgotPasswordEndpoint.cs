using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

public static class ForgotPasswordEndpoint
{
    public static void MapForgotPassword(this IEndpointRouteBuilder app)
    {
        app.MapPost("/forgot-password", async (
            ForgotPasswordRequest request,
            RecepcionDbContext db,
            IOptions<CustomerPortalSettings> portalSettings,
            IEmailService emailService,
            IAppLogger<string> logger) =>
        {
            var user = await db.CustomerUsers.FirstOrDefaultAsync(x => x.UserName == request.UserName);

            // El token NUNCA se devuelve en la respuesta: solo se envía al correo registrado del
            // usuario. La respuesta es idéntica exista o no el usuario, para no permitir enumeración
            // de usernames ni habilitar un account takeover vía Postman/DevTools.
            if (user is not null && user.IsActive && !string.IsNullOrWhiteSpace(user.Email))
            {
                var token = await CustomerUserAccountHelper.IssueTokenAsync(db, user.Id, CustomerUserTokenPurpose.PasswordReset);
                await db.SaveChangesAsync();

                var resetUrl = CustomerUserAccountHelper.BuildPasswordResetUrl(portalSettings.Value, token.Token);
                var message = CustomerUserAccountHelper.BuildPasswordResetEmail(user, resetUrl);

                try
                {
                    await emailService.SendAsync(message, EmailOperationCodes.CorporateOperations);
                }
                catch (Exception ex)
                {
                    // No se expone el error al caller: revelarlo permitiría inferir que el usuario existe.
                    logger.LogError("No se pudo enviar el correo de recuperación de contraseña para el usuario {0}: {1}", user.UserName, ex.Message);
                }
            }

            return Results.Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Si el usuario existe, se envió un correo con instrucciones para restablecer la contraseña.",
                StatusCode = StatusCodes.Status200OK,
                Data = new { }
            });
        })
        .WithName("ForgotCustomerPassword")
        .Produces<ApiResponse<object>>(StatusCodes.Status200OK)
        .AllowAnonymous();
    }
}
