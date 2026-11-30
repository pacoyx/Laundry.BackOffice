/// <summary>
/// Datos básicos editables de un mantenimiento ya registrado.
/// No incluye la parada del activo (fuera de servicio / fechas de fin): eso se maneja al registrar y finalizar.
/// </summary>
public record UpdateFixedAssetMaintenanceRequest(
    DateTime Date,
    FixedAssetMaintenanceType Type,
    string Description,
    decimal Cost,
    string? Observations,
    DateTime? NextMaintenanceDate,
    string? ServiceProvider = null);
