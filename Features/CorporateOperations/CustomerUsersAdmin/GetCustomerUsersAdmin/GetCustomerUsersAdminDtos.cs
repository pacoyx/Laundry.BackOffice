public record CustomerUserAdminResponse(
    long Id,
    string FullName,
    string Email,
    string UserName,
    int CustomerId,
    string CustomerName,
    string RoleName,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    // Estado calculado: Activo | Pendiente (nunca activó su cuenta) | Desactivado. Ver CustomerUserStatusNames.
    string Status
);
