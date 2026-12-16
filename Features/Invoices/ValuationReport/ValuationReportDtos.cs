public sealed class ValuationReportFilter
{
    public int CustomerId { get; set; }

    public DateTime FromDate { get; set; }

    public DateTime ToDate { get; set; }

    public long? CustomerSiteId { get; set; }

    public long? CustomerAreaId { get; set; }
}

public sealed class ValuationReportGuideRowDto
{
    public long Id { get; set; }

    public string GuideNumber { get; set; } = string.Empty;

    public string? PhysicalGuideNumber { get; set; }

    public DateTime PickupDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public bool HasPhysicalGuidePhoto { get; set; }

    public string? CustomerSiteName { get; set; }

    public string? CustomerAreaName { get; set; }
}

public sealed class ValuationReportServiceColumnDto
{
    public int ServiceItemId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public bool IsPricedByWeight { get; set; }
}

public sealed class ValuationReportPivotRowDto
{
    public DateTime Date { get; set; }

    public string? PhysicalGuideNumber { get; set; }

    public string? CustomerSiteName { get; set; }

    public string? CustomerAreaName { get; set; }

    public Dictionary<int, decimal> QuantitiesByServiceItemId { get; set; } = new();

    public decimal RowTotal { get; set; }
}

public sealed class ValuationReportPivotDto
{
    public List<ValuationReportServiceColumnDto> Services { get; set; } = new();

    public List<ValuationReportPivotRowDto> Rows { get; set; } = new();

    public Dictionary<int, decimal> ColumnTotals { get; set; } = new();

    public decimal GrandTotal { get; set; }

    // Precio unitario de la tarifa del cliente por servicio (null si el servicio no está tarifado o su precio es 0).
    public Dictionary<int, decimal?> ColumnUnitPrices { get; set; } = new();

    // Importe por servicio = ColumnTotals × ColumnUnitPrices (redondeado a 2 decimales; 0 si no hay precio).
    public Dictionary<int, decimal> ColumnAmounts { get; set; } = new();

    public decimal GrandAmount { get; set; }

    // Tasa de IGV (InvoiceSettings.IgvRate, p. ej. 0.18). GrandAmount es el subtotal sin IGV.
    public decimal IgvRate { get; set; }

    // IGV = GrandAmount × IgvRate (redondeado a 2 decimales).
    public decimal IgvAmount { get; set; }

    // Total = GrandAmount + IgvAmount.
    public decimal TotalWithIgv { get; set; }
}

public sealed class ValuationReportResponse
{
    public string CustomerName { get; set; } = string.Empty;

    public List<ValuationReportGuideRowDto> Guides { get; set; } = new();

    public ValuationReportPivotDto Pivot { get; set; } = new();

    public int PhotoCount { get; set; }
}

public sealed class ValuationReportSiteDto
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public List<ValuationReportAreaDto> Areas { get; set; } = new();
}

public sealed class ValuationReportAreaDto
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
