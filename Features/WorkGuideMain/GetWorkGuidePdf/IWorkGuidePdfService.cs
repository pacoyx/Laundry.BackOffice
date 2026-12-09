public interface IWorkGuidePdfService
{
    /// <summary>
    /// Genera el documento de la guia de trabajo (ticket + anexo de fotos) en PDF o PNG. Devuelve null si la guia no existe.
    /// </summary>
    Task<WorkGuidePdfResult?> GenerateAsync(int workGuideId, WorkGuideDocumentFormat format = WorkGuideDocumentFormat.Pdf, CancellationToken cancellationToken = default);
}

public enum WorkGuideDocumentFormat
{
    Pdf,
    Png
}

public sealed record WorkGuidePdfResult(byte[] Content, string FileName, string ContentType);
