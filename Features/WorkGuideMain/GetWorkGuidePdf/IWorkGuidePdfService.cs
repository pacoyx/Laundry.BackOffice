public interface IWorkGuidePdfService
{
    /// <summary>
    /// Genera el PDF de la guia de trabajo (ticket + anexo de fotos). Devuelve null si la guia no existe.
    /// </summary>
    Task<WorkGuidePdfResult?> GenerateAsync(int workGuideId, CancellationToken cancellationToken = default);
}

public sealed record WorkGuidePdfResult(byte[] Content, string FileName);
