public interface IPickupGuideReceiptPdfService
{
    /// <param name="includePhysicalGuidePhotos">
    /// Incluye las fotos de la guía física (tomadas en Pickup Mobile) como evidencia.
    /// Se usa en la constancia inicial (paso a Collected) y en la corregida tras una revisión.
    /// </param>
    Task<byte[]> GenerateAsync(long pickupGuideId, bool includePhysicalGuidePhotos = false, CancellationToken cancellationToken = default);
}
