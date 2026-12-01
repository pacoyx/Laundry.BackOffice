public interface IValuationReportService
{
    Task<ValuationReportResponse> GetDataAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default);

    Task<byte[]> GeneratePhotosPdfAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default);

    Task<byte[]> GenerateSummaryPdfAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default);

    Task<byte[]> GenerateSummaryExcelAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default);

    // Valida que la sede/área del filtro pertenezcan al cliente (y el área a la sede). Devuelve
    // el mensaje de error o null si es válido (o si no se filtró por sede/área).
    Task<string?> ValidateSiteAndAreaAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default);

    Task<List<ValuationReportSiteDto>> GetSitesAsync(int customerId, CancellationToken cancellationToken = default);
}
