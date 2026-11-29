using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;

public class ValuationReportService : IValuationReportService
{
    private readonly RecepcionDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly IImageCompressor _imageCompressor;
    private readonly ICompanyProfileService _companyProfileService;

    public ValuationReportService(
        RecepcionDbContext db,
        IFileStorageService storage,
        IImageCompressor imageCompressor,
        ICompanyProfileService companyProfileService)
    {
        _db = db;
        _storage = storage;
        _imageCompressor = imageCompressor;
        _companyProfileService = companyProfileService;
    }

    public async Task<ValuationReportResponse> GetDataAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default)
    {
        var guides = await LoadGuidesAsync(filter, cancellationToken);
        var customerName = await ResolveCustomerNameAsync(filter.CustomerId, cancellationToken);

        return new ValuationReportResponse
        {
            CustomerName = customerName,
            Guides = guides.Select(ToGuideRow).OrderBy(x => x.PickupDate).ToList(),
            Pivot = BuildPivot(guides),
            PhotoCount = guides.Sum(g => g.Attachments.Count(a => a.AttachmentType == PickupGuideAttachmentType.PhysicalGuidePhoto))
        };
    }

    public async Task<byte[]> GeneratePhotosPdfAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default)
    {
        var guides = await LoadGuidesAsync(filter, cancellationToken);
        var customerName = await ResolveCustomerNameAsync(filter.CustomerId, cancellationToken);

        var photoItems = new List<ValuationReportPhotoItem>();
        foreach (var guide in guides.OrderBy(g => g.PickupDate).ThenBy(g => g.GuideNumber))
        {
            var physicalGuidePhotos = guide.Attachments
                .Where(a => a.AttachmentType == PickupGuideAttachmentType.PhysicalGuidePhoto)
                .OrderBy(a => a.CreatedAt);

            foreach (var attachment in physicalGuidePhotos)
            {
                var bytes = await ReadAllBytesAsync(attachment.FilePath, cancellationToken);
                photoItems.Add(new ValuationReportPhotoItem
                {
                    GuideNumber = guide.GuideNumber,
                    PhysicalGuideNumber = guide.PhysicalGuideNumber,
                    PickupDate = guide.PickupDate,
                    ImageBytes = _imageCompressor.CompressToJpeg(bytes)
                });
            }
        }

        var logoImage = await _companyProfileService.GetCompanyLogoBytesAsync(cancellationToken);
        var document = new ValuationReportPhotosPdfDocument(photoItems, customerName, filter, logoImage);
        return document.GeneratePdf();
    }

    public async Task<byte[]> GenerateSummaryPdfAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default)
    {
        var guides = await LoadGuidesAsync(filter, cancellationToken);
        var customerName = await ResolveCustomerNameAsync(filter.CustomerId, cancellationToken);
        var pivot = BuildPivot(guides);
        var logoImage = await _companyProfileService.GetCompanyLogoBytesAsync(cancellationToken);

        var document = new ValuationReportSummaryPdfDocument(pivot, customerName, filter, logoImage);
        return document.GeneratePdf();
    }

    public async Task<byte[]> GenerateSummaryExcelAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default)
    {
        var guides = await LoadGuidesAsync(filter, cancellationToken);
        var customerName = await ResolveCustomerNameAsync(filter.CustomerId, cancellationToken);
        var pivot = BuildPivot(guides);

        return ValuationReportSummaryExcelBuilder.Build(pivot, customerName, filter);
    }

    private async Task<List<PickupGuide>> LoadGuidesAsync(ValuationReportFilter filter, CancellationToken cancellationToken)
    {
        var fromDate = filter.FromDate.Date;
        var toDate = filter.ToDate.Date;

        return await _db.PickupGuides
            .AsNoTracking()
            .Include(x => x.Details).ThenInclude(d => d.ServiceItem)
            .Include(x => x.Attachments)
            .Where(x => x.CustomerId == filter.CustomerId
                && x.PickupDate.Date >= fromDate
                && x.PickupDate.Date <= toDate
                && x.Status != PickupGuideStatus.Cancelled)
            .ToListAsync(cancellationToken);
    }

    private async Task<string> ResolveCustomerNameAsync(int customerId, CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .Include(x => x.BillingProfile)
            .FirstOrDefaultAsync(x => x.Id == customerId, cancellationToken);

        return customer is null ? "-" : PickupGuidesEndpoints.GetCustomerDisplayName(customer);
    }

    private static ValuationReportGuideRowDto ToGuideRow(PickupGuide guide) => new()
    {
        Id = guide.Id,
        GuideNumber = guide.GuideNumber,
        PhysicalGuideNumber = guide.PhysicalGuideNumber,
        PickupDate = guide.PickupDate,
        Status = guide.Status.ToString(),
        TotalAmount = guide.TotalAmount,
        HasPhysicalGuidePhoto = guide.Attachments.Any(a => a.AttachmentType == PickupGuideAttachmentType.PhysicalGuidePhoto)
    };

    // Pivote: una fila por guía (fecha + número de guía física), columnas = servicio, valor =
    // cantidad (o peso, según el servicio). Si una guía tiene varias líneas del mismo servicio
    // se suman en la misma celda.
    private static ValuationReportPivotDto BuildPivot(List<PickupGuide> guides)
    {
        var services = guides
            .SelectMany(g => g.Details)
            .Select(d => new ValuationReportServiceColumnDto
            {
                ServiceItemId = d.ServiceItemId,
                ServiceName = d.ServiceItem.Name,
                IsPricedByWeight = d.ServiceItem.IsPeso == "S"
            })
            .DistinctBy(s => s.ServiceItemId)
            .OrderBy(s => s.ServiceName)
            .ToList();

        var rowsByGuide = new List<ValuationReportPivotRowDto>();

        var orderedGuides = guides
            .OrderBy(g => g.PickupDate.Date)
            .ThenBy(g => g.PhysicalGuideNumber ?? string.Empty)
            .ThenBy(g => g.GuideNumber);

        foreach (var guide in orderedGuides)
        {
            var row = new ValuationReportPivotRowDto
            {
                Date = guide.PickupDate.Date,
                PhysicalGuideNumber = string.IsNullOrWhiteSpace(guide.PhysicalGuideNumber) ? null : guide.PhysicalGuideNumber.Trim()
            };
            rowsByGuide.Add(row);

            foreach (var detail in guide.Details)
            {
                var isPricedByWeight = detail.ServiceItem.IsPeso == "S";
                var basis = isPricedByWeight ? detail.Weight ?? 0 : detail.Quantity;

                row.QuantitiesByServiceItemId[detail.ServiceItemId] =
                    row.QuantitiesByServiceItemId.GetValueOrDefault(detail.ServiceItemId) + basis;
            }
        }

        foreach (var row in rowsByGuide)
        {
            row.RowTotal = row.QuantitiesByServiceItemId.Values.Sum();
        }

        var columnTotals = services.ToDictionary(
            s => s.ServiceItemId,
            s => rowsByGuide.Sum(r => r.QuantitiesByServiceItemId.GetValueOrDefault(s.ServiceItemId)));

        return new ValuationReportPivotDto
        {
            Services = services,
            Rows = rowsByGuide,
            ColumnTotals = columnTotals,
            GrandTotal = columnTotals.Values.Sum()
        };
    }

    private async Task<byte[]> ReadAllBytesAsync(string filePath, CancellationToken cancellationToken)
    {
        await using var stream = await _storage.OpenReadAsync(filePath, cancellationToken);
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream, cancellationToken);
        return memoryStream.ToArray();
    }
}

public sealed class ValuationReportPhotoItem
{
    public string GuideNumber { get; set; } = string.Empty;

    public string? PhysicalGuideNumber { get; set; }

    public DateTime PickupDate { get; set; }

    public byte[] ImageBytes { get; set; } = Array.Empty<byte>();
}
