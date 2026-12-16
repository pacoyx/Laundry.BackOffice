using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;

public class ValuationReportService : IValuationReportService
{
    private readonly RecepcionDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly IImageCompressor _imageCompressor;
    private readonly ICompanyProfileService _companyProfileService;
    private readonly decimal _igvRate;

    public ValuationReportService(
        RecepcionDbContext db,
        IFileStorageService storage,
        IImageCompressor imageCompressor,
        ICompanyProfileService companyProfileService,
        Microsoft.Extensions.Options.IOptions<InvoiceSettings> invoiceSettings)
    {
        _db = db;
        _storage = storage;
        _imageCompressor = imageCompressor;
        _companyProfileService = companyProfileService;
        // Misma tasa que la facturación; 18% si no está configurada (mismo criterio que SaleService).
        _igvRate = invoiceSettings.Value.IgvRate > 0 ? invoiceSettings.Value.IgvRate : 0.18m;
    }

    public async Task<ValuationReportResponse> GetDataAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default)
    {
        var guides = await LoadGuidesAsync(filter, cancellationToken);
        var customerName = await ResolveCustomerNameAsync(filter.CustomerId, cancellationToken);

        return new ValuationReportResponse
        {
            CustomerName = customerName,
            Guides = guides.Select(ToGuideRow).OrderBy(x => x.PickupDate).ToList(),
            Pivot = await BuildPricedPivotAsync(guides, filter, cancellationToken),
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
                    CustomerSiteName = guide.CustomerSite?.Name,
                    CustomerAreaName = guide.CustomerArea?.Name,
                    ImageBytes = _imageCompressor.CompressToJpeg(bytes)
                });
            }
        }

        var logoImage = await _companyProfileService.GetCompanyLogoBytesAsync(cancellationToken);
        var scope = await ResolveSiteAndAreaNamesAsync(filter, cancellationToken);
        var document = new ValuationReportPhotosPdfDocument(photoItems, customerName, filter, logoImage, scope.SiteName, scope.AreaName);
        return document.GeneratePdf();
    }

    public async Task<byte[]> GenerateSummaryPdfAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default)
    {
        var guides = await LoadGuidesAsync(filter, cancellationToken);
        var customerName = await ResolveCustomerNameAsync(filter.CustomerId, cancellationToken);
        var pivot = await BuildPricedPivotAsync(guides, filter, cancellationToken);
        var logoImage = await _companyProfileService.GetCompanyLogoBytesAsync(cancellationToken);
        var scope = await ResolveSiteAndAreaNamesAsync(filter, cancellationToken);

        var document = new ValuationReportSummaryPdfDocument(pivot, customerName, filter, logoImage, scope.SiteName, scope.AreaName);
        return document.GeneratePdf();
    }

    public async Task<byte[]> GenerateSummaryExcelAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default)
    {
        var guides = await LoadGuidesAsync(filter, cancellationToken);
        var customerName = await ResolveCustomerNameAsync(filter.CustomerId, cancellationToken);
        var pivot = await BuildPricedPivotAsync(guides, filter, cancellationToken);
        var scope = await ResolveSiteAndAreaNamesAsync(filter, cancellationToken);

        return ValuationReportSummaryExcelBuilder.Build(pivot, customerName, filter, scope.SiteName, scope.AreaName);
    }

    public async Task<string?> ValidateSiteAndAreaAsync(ValuationReportFilter filter, CancellationToken cancellationToken = default)
    {
        if (filter.CustomerSiteId is long siteId)
        {
            var siteBelongsToCustomer = await _db.CustomerSites
                .AsNoTracking()
                .AnyAsync(x => x.Id == siteId && x.CustomerId == filter.CustomerId, cancellationToken);

            if (!siteBelongsToCustomer)
            {
                return "La sede seleccionada no pertenece al cliente.";
            }
        }

        if (filter.CustomerAreaId is long areaId)
        {
            var area = await _db.CustomerAreas
                .AsNoTracking()
                .Where(x => x.Id == areaId)
                .Select(x => new { x.CustomerSiteId, x.CustomerSite.CustomerId })
                .FirstOrDefaultAsync(cancellationToken);

            if (area is null || area.CustomerId != filter.CustomerId)
            {
                return "El área seleccionada no pertenece al cliente.";
            }

            if (filter.CustomerSiteId is long selectedSiteId && area.CustomerSiteId != selectedSiteId)
            {
                return "El área seleccionada no pertenece a la sede indicada.";
            }
        }

        return null;
    }

    // Todas las sedes del cliente (activas e inactivas: el reporte es histórico) con todas sus áreas.
    public async Task<List<ValuationReportSiteDto>> GetSitesAsync(int customerId, CancellationToken cancellationToken = default)
    {
        var sites = await _db.CustomerSites
            .AsNoTracking()
            .Include(x => x.Areas)
            .Where(x => x.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        return sites
            .OrderBy(x => x.Name)
            .Select(x => new ValuationReportSiteDto
            {
                Id = x.Id,
                Name = x.Name,
                IsActive = x.IsActive,
                Areas = x.Areas
                    .OrderBy(a => a.Name)
                    .Select(a => new ValuationReportAreaDto
                    {
                        Id = a.Id,
                        Name = a.Name,
                        IsActive = a.IsActive
                    })
                    .ToList()
            })
            .ToList();
    }

    private async Task<List<PickupGuide>> LoadGuidesAsync(ValuationReportFilter filter, CancellationToken cancellationToken)
    {
        var fromDate = filter.FromDate.Date;
        var toDate = filter.ToDate.Date;

        var query = _db.PickupGuides
            .AsNoTracking()
            .Include(x => x.Details).ThenInclude(d => d.ServiceItem)
            .Include(x => x.Attachments)
            .Include(x => x.CustomerSite)
            .Include(x => x.CustomerArea)
            .Where(x => x.CustomerId == filter.CustomerId
                && x.PickupDate.Date >= fromDate
                && x.PickupDate.Date <= toDate
                && x.Status != PickupGuideStatus.Cancelled);

        if (filter.CustomerSiteId is long siteId)
        {
            query = query.Where(x => x.CustomerSiteId == siteId);
        }

        if (filter.CustomerAreaId is long areaId)
        {
            query = query.Where(x => x.CustomerAreaId == areaId);
        }

        return await query.ToListAsync(cancellationToken);
    }

    // Nombres de la sede/área filtradas, para el encabezado de los PDF/Excel (null si no se filtró).
    private async Task<(string? SiteName, string? AreaName)> ResolveSiteAndAreaNamesAsync(ValuationReportFilter filter, CancellationToken cancellationToken)
    {
        string? siteName = null;
        string? areaName = null;

        if (filter.CustomerSiteId is long siteId)
        {
            siteName = await _db.CustomerSites
                .AsNoTracking()
                .Where(x => x.Id == siteId)
                .Select(x => x.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (filter.CustomerAreaId is long areaId)
        {
            areaName = await _db.CustomerAreas
                .AsNoTracking()
                .Where(x => x.Id == areaId)
                .Select(x => x.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return (siteName, areaName);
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
        HasPhysicalGuidePhoto = guide.Attachments.Any(a => a.AttachmentType == PickupGuideAttachmentType.PhysicalGuidePhoto),
        CustomerSiteName = guide.CustomerSite?.Name,
        CustomerAreaName = guide.CustomerArea?.Name
    };

    // Pivote + bloque de valorización (Cantidad total / Precio unitario / Importe) con la tarifa del cliente.
    private async Task<ValuationReportPivotDto> BuildPricedPivotAsync(
        List<PickupGuide> guides,
        ValuationReportFilter filter,
        CancellationToken cancellationToken)
    {
        var pivot = BuildPivot(guides);
        var unitPrices = await LoadTariffUnitPricesAsync(filter, cancellationToken);
        ApplyPricing(pivot, unitPrices, _igvRate);
        return pivot;
    }

    // Tarifa de referencia para el período: mismo criterio que al crear guías de recojo
    // (tarifa IsActive del cliente), tomada con referencia a la fecha fin del período:
    //   1) tarifa activa cuya vigencia cubra filter.ToDate (EffectiveFrom <= ToDate y
    //      EffectiveTo null o >= ToDate), la de EffectiveFrom más reciente (desempate: Version, Id);
    //   2) si ninguna la cubre, la tarifa activa más reciente (EffectiveFrom, Version, Id descendente).
    // Devuelve ServiceItemId -> UnitPrice (sin incluir precios 0).
    private async Task<Dictionary<int, decimal>> LoadTariffUnitPricesAsync(ValuationReportFilter filter, CancellationToken cancellationToken)
    {
        var referenceDate = filter.ToDate.Date;

        var activeLists = _db.CustomerPriceLists
            .AsNoTracking()
            .Where(x => x.CustomerId == filter.CustomerId && x.IsActive);

        var priceListId = await activeLists
            .Where(x => x.EffectiveFrom.Date <= referenceDate
                && (x.EffectiveTo == null || x.EffectiveTo.Value.Date >= referenceDate))
            .OrderByDescending(x => x.EffectiveFrom)
            .ThenByDescending(x => x.Version)
            .ThenByDescending(x => x.Id)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        priceListId ??= await activeLists
            .OrderByDescending(x => x.EffectiveFrom)
            .ThenByDescending(x => x.Version)
            .ThenByDescending(x => x.Id)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (priceListId is null)
        {
            return new Dictionary<int, decimal>();
        }

        var details = await _db.CustomerPriceListDetails
            .AsNoTracking()
            .Where(x => x.CustomerPriceListId == priceListId.Value && x.UnitPrice != 0)
            .Select(x => new { x.ServiceItemId, x.UnitPrice })
            .ToListAsync(cancellationToken);

        return details
            .GroupBy(x => x.ServiceItemId)
            .ToDictionary(g => g.Key, g => g.First().UnitPrice);
    }

    private static void ApplyPricing(ValuationReportPivotDto pivot, Dictionary<int, decimal> unitPrices, decimal igvRate)
    {
        pivot.ColumnUnitPrices = new Dictionary<int, decimal?>();
        pivot.ColumnAmounts = new Dictionary<int, decimal>();

        foreach (var service in pivot.Services)
        {
            decimal? unitPrice = unitPrices.TryGetValue(service.ServiceItemId, out var price) ? price : null;
            var quantity = pivot.ColumnTotals.GetValueOrDefault(service.ServiceItemId);

            pivot.ColumnUnitPrices[service.ServiceItemId] = unitPrice;
            pivot.ColumnAmounts[service.ServiceItemId] = unitPrice is decimal p
                ? Math.Round(quantity * p, 2, MidpointRounding.AwayFromZero)
                : 0m;
        }

        pivot.GrandAmount = pivot.ColumnAmounts.Values.Sum();
        pivot.IgvRate = igvRate;
        pivot.IgvAmount = Math.Round(pivot.GrandAmount * igvRate, 2, MidpointRounding.AwayFromZero);
        pivot.TotalWithIgv = pivot.GrandAmount + pivot.IgvAmount;
    }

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
                PhysicalGuideNumber = string.IsNullOrWhiteSpace(guide.PhysicalGuideNumber) ? null : guide.PhysicalGuideNumber.Trim(),
                CustomerSiteName = guide.CustomerSite?.Name,
                CustomerAreaName = guide.CustomerArea?.Name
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

    public string? CustomerSiteName { get; set; }

    public string? CustomerAreaName { get; set; }

    public byte[] ImageBytes { get; set; } = Array.Empty<byte>();
}
