using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Estados calculados de un usuario del portal de clientes (no se persisten).
/// </summary>
public static class CustomerUserStatusNames
{
    public const string Activo = "Activo";
    public const string Pendiente = "Pendiente";
    public const string Desactivado = "Desactivado";
}

/// <summary>
/// Lógica compartida de cuentas del portal de clientes: estado calculado, emisión de tokens
/// de activación / recuperación, plantillas de correo y regla del último Administrador Empresa.
/// La usan tanto los endpoints del propio portal como los de administración interna (BackOffice).
/// </summary>
public static class CustomerUserAccountHelper
{
    public const int ActivationTokenHours = 48;
    public const int PasswordResetTokenHours = 2;

    /// <summary>
    /// Activo: IsActive. Pendiente: nunca activó su cuenta (sin contraseña). Desactivado: tenía cuenta y fue desactivado.
    /// </summary>
    public static string GetStatus(CustomerUser user)
    {
        if (user.IsActive)
        {
            return CustomerUserStatusNames.Activo;
        }

        return string.IsNullOrEmpty(user.PasswordHash)
            ? CustomerUserStatusNames.Pendiente
            : CustomerUserStatusNames.Desactivado;
    }

    public static bool IsPending(CustomerUser user) => GetStatus(user) == CustomerUserStatusNames.Pendiente;

    /// <summary>
    /// Invalida los tokens no usados del mismo propósito y agrega uno nuevo al contexto (no guarda cambios).
    /// </summary>
    public static async Task<CustomerUserToken> IssueTokenAsync(RecepcionDbContext db, long customerUserId, string purpose)
    {
        var pendingTokens = await db.CustomerUserTokens
            .Where(x => x.CustomerUserId == customerUserId && x.Purpose == purpose && !x.IsUsed)
            .ToListAsync();
        foreach (var pending in pendingTokens)
        {
            pending.IsUsed = true;
        }

        var hours = purpose == CustomerUserTokenPurpose.PasswordReset ? PasswordResetTokenHours : ActivationTokenHours;

        var token = new CustomerUserToken
        {
            CustomerUserId = customerUserId,
            Token = CustomerPortalTokenGenerator.Generate(),
            Purpose = purpose,
            ExpiresAt = DateTime.UtcNow.AddHours(hours),
            IsUsed = false
        };

        await db.CustomerUserTokens.AddAsync(token);
        return token;
    }

    public static string BuildActivationUrl(CustomerPortalSettings settings, string token)
        => $"{settings.BaseUrl.TrimEnd('/')}/activate-account?token={Uri.EscapeDataString(token)}";

    public static string BuildPasswordResetUrl(CustomerPortalSettings settings, string token)
        => $"{settings.BaseUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";

    public static EmailMessage BuildPasswordResetEmail(CustomerUser user, string resetUrl)
    {
        var safeFullName = WebUtility.HtmlEncode(user.FullName);

        return new EmailMessage(
            new[] { user.Email },
            "Recuperación de contraseña - Portal de Clientes",
            $"""
            <p>Hola {safeFullName},</p>
            <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta del portal de clientes.</p>
            <p><a href="{resetUrl}">Haz clic aquí para crear una nueva contraseña</a></p>
            <p>Este enlace expira en {PasswordResetTokenHours} horas. Si no solicitaste este cambio, puedes ignorar este correo.</p>
            """,
            Array.Empty<EmailAttachment>()
        );
    }

    public static EmailMessage BuildActivationEmail(CustomerUser user, string activationUrl)
    {
        var safeFullName = WebUtility.HtmlEncode(user.FullName);
        var safeUserName = WebUtility.HtmlEncode(user.UserName);

        return new EmailMessage(
            new[] { user.Email },
            "Activa tu cuenta - Portal de Clientes",
            $"""
            <p>Hola {safeFullName},</p>
            <p>Se creó una cuenta para ti en el portal de clientes con el usuario <strong>{safeUserName}</strong>.</p>
            <p><a href="{activationUrl}">Haz clic aquí para activar tu cuenta y crear tu contraseña</a></p>
            <p>Este enlace expira en {ActivationTokenHours} horas. Si no esperabas este correo, puedes ignorarlo.</p>
            """,
            Array.Empty<EmailAttachment>()
        );
    }

    /// <summary>
    /// Regla de negocio: debe quedar al menos un Administrador Empresa activo en el cliente.
    /// Devuelve true si desactivar al usuario dejaría a la empresa sin administradores activos.
    /// </summary>
    public static async Task<bool> WouldLeaveNoActiveAdministratorAsync(RecepcionDbContext db, CustomerUser user)
    {
        if (!user.IsActive || user.CustomerRole.Name != CustomerRoleNames.AdministradorEmpresa)
        {
            return false;
        }

        var otherActiveAdmins = await db.CustomerUsers
            .Include(x => x.CustomerRole)
            .AnyAsync(x => x.CustomerId == user.CustomerId
                && x.Id != user.Id
                && x.IsActive
                && x.CustomerRole.Name == CustomerRoleNames.AdministradorEmpresa);

        return !otherActiveAdmins;
    }

    public const string LastAdministratorMessage = "Debe existir al menos un Administrador Empresa activo.";

    /// <summary>
    /// Descripción del usuario interno (BackOffice) que ejecuta la acción, para los logs de auditoría.
    /// </summary>
    public static string DescribeInternalUser(ClaimsPrincipal principal)
    {
        var userName = principal.Identity?.Name
            ?? principal.FindFirst(JwtRegisteredClaimNames.UniqueName)?.Value
            ?? principal.FindFirst(ClaimTypes.Name)?.Value
            ?? "desconocido";

        return $"{userName} (id {principal.GetUserId()?.ToString() ?? "?"})";
    }
}
