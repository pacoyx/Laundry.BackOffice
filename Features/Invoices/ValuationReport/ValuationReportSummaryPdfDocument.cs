using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

public class ValuationReportSummaryPdfDocument : IDocument
{
    private readonly ValuationReportPivotDto _pivot;
    private readonly string _customerName;
    private readonly ValuationReportFilter _filter;
    private readonly byte[]? _logoImage;
    private readonly string? _siteName;
    private readonly string? _areaName;
    private readonly DateTime _generatedAt;

    public ValuationReportSummaryPdfDocument(
        ValuationReportPivotDto pivot,
        string customerName,
        ValuationReportFilter filter,
        byte[]? logoImage = null,
        string? siteName = null,
        string? areaName = null)
    {
        _pivot = pivot;
        _customerName = customerName;
        _filter = filter;
        _logoImage = logoImage;
        _siteName = siteName;
        _areaName = areaName;
        _generatedAt = DateTime.Now;
    }

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(30);
            page.DefaultTextStyle(x => x.FontSize(8));

            page.Header().Element(ComposeHeader);
            page.Content().Element(ComposeContent);
            page.Footer().Element(ComposeFooter);
        });
    }

    private void ComposeHeader(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                if (_logoImage is not null)
                {
                    row.ConstantItem(60).Height(60).Image(_logoImage).FitArea();
                }

                row.RelativeItem().Column(col =>
                {
                    col.Item().AlignCenter().Text("VALORIZACIÓN DEL MES - RESUMEN DE SERVICIOS").FontSize(14).Bold();
                    col.Item().AlignCenter().Text($"Generado el: {_generatedAt:dd/MM/yyyy HH:mm}").FontSize(8);
                });
            });

            column.Item().PaddingTop(8).Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.Span("Cliente: ").Bold();
                    text.Span(_customerName);
                });
                row.RelativeItem().Text(text =>
                {
                    text.Span("Periodo: ").Bold();
                    text.Span($"{_filter.FromDate:dd/MM/yyyy} - {_filter.ToDate:dd/MM/yyyy}");
                });
            });

            if (_filter.CustomerSiteId.HasValue || _filter.CustomerAreaId.HasValue)
            {
                column.Item().PaddingTop(2).Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        if (_filter.CustomerSiteId.HasValue)
                        {
                            text.Span("Sede: ").Bold();
                            text.Span(_siteName ?? "-");
                        }
                    });
                    row.RelativeItem().Text(text =>
                    {
                        if (_filter.CustomerAreaId.HasValue)
                        {
                            text.Span("Área: ").Bold();
                            text.Span(_areaName ?? "-");
                        }
                    });
                });
            }

            column.Item().PaddingTop(5).LineHorizontal(1).LineColor(Colors.Grey.Darken1);
        });
    }

    private void ComposeContent(IContainer container)
    {
        if (_pivot.Services.Count == 0)
        {
            container.PaddingTop(40).AlignCenter()
                .Text("No se encontraron servicios registrados en el periodo seleccionado.").Italic();
            return;
        }

        // Con muchas columnas de servicios, Sede y Área se angostan (el texto envuelve dentro de la celda).
        var manyServices = _pivot.Services.Count > 10;
        var siteWidth = manyServices ? 1.1f : 1.5f;
        var areaWidth = manyServices ? 1f : 1.3f;

        container.PaddingTop(10).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1.3f);
                columns.RelativeColumn(1.4f);
                columns.RelativeColumn(siteWidth);
                columns.RelativeColumn(areaWidth);
                foreach (var _ in _pivot.Services)
                {
                    columns.RelativeColumn(1f);
                }
                columns.RelativeColumn(1.1f);
            });

            table.Header(header =>
            {
                header.Cell().Element(HeaderCellStyle).Text("Fecha");
                header.Cell().Element(HeaderCellStyle).Text("Guía física");
                header.Cell().Element(HeaderCellStyle).Text("Sede");
                header.Cell().Element(HeaderCellStyle).Text("Área");
                foreach (var service in _pivot.Services)
                {
                    header.Cell().Element(HeaderCellStyle).AlignRight().Text(service.ServiceName);
                }
                header.Cell().Element(HeaderCellStyle).AlignRight().Text("Total");

                static IContainer HeaderCellStyle(IContainer c) =>
                    c.DefaultTextStyle(x => x.Bold().FontColor(Colors.White))
                     .Background(Colors.Blue.Darken2)
                     .Padding(4);
            });

            foreach (var row in _pivot.Rows)
            {
                table.Cell().Element(CellStyle).Text(row.Date.ToString("dd/MM/yyyy"));
                table.Cell().Element(CellStyle).Text(row.PhysicalGuideNumber ?? "—");
                table.Cell().Element(CellStyle).Text(row.CustomerSiteName ?? string.Empty);
                table.Cell().Element(CellStyle).Text(row.CustomerAreaName ?? string.Empty);
                foreach (var service in _pivot.Services)
                {
                    var value = row.QuantitiesByServiceItemId.GetValueOrDefault(service.ServiceItemId);
                    table.Cell().Element(CellStyle).AlignRight().Text(value == 0 ? "-" : value.ToString("N2"));
                }
                table.Cell().Element(CellStyle).AlignRight().Text(row.RowTotal.ToString("N2"));
            }

            table.Cell().Element(TotalCellStyle).Text("TOTAL");
            table.Cell().Element(TotalCellStyle).Text(string.Empty);
            table.Cell().Element(TotalCellStyle).Text(string.Empty);
            table.Cell().Element(TotalCellStyle).Text(string.Empty);
            foreach (var service in _pivot.Services)
            {
                var columnTotal = _pivot.ColumnTotals.GetValueOrDefault(service.ServiceItemId);
                table.Cell().Element(TotalCellStyle).AlignRight().Text(columnTotal.ToString("N2"));
            }
            table.Cell().Element(TotalCellStyle).AlignRight().Text(_pivot.GrandTotal.ToString("N2"));

            // Fila vacía de separación (baja altura) y bloque de valorización con la tarifa del cliente.
            table.Cell().ColumnSpan((uint)(_pivot.Services.Count + 5)).Height(8);

            table.Cell().Element(SummaryCellStyle).Text("Cantidad total").Bold();
            table.Cell().Element(SummaryCellStyle).Text(string.Empty);
            table.Cell().Element(SummaryCellStyle).Text(string.Empty);
            table.Cell().Element(SummaryCellStyle).Text(string.Empty);
            foreach (var service in _pivot.Services)
            {
                var quantity = _pivot.ColumnTotals.GetValueOrDefault(service.ServiceItemId);
                table.Cell().Element(SummaryCellStyle).AlignRight().Text(quantity.ToString("N2"));
            }
            table.Cell().Element(SummaryCellStyle).AlignRight().Text(_pivot.GrandTotal.ToString("N2")).Bold();

            table.Cell().Element(SummaryCellStyle).Text("Precio unitario").Bold();
            table.Cell().Element(SummaryCellStyle).Text(string.Empty);
            table.Cell().Element(SummaryCellStyle).Text(string.Empty);
            table.Cell().Element(SummaryCellStyle).Text(string.Empty);
            foreach (var service in _pivot.Services)
            {
                var unitPrice = _pivot.ColumnUnitPrices.GetValueOrDefault(service.ServiceItemId);
                table.Cell().Element(SummaryCellStyle).AlignRight().Text(unitPrice is decimal price ? price.ToString("N2") : "—");
            }
            table.Cell().Element(SummaryCellStyle).Text(string.Empty);

            table.Cell().Element(TotalCellStyle).Text("Importe");
            table.Cell().Element(TotalCellStyle).Text(string.Empty);
            table.Cell().Element(TotalCellStyle).Text(string.Empty);
            table.Cell().Element(TotalCellStyle).Text(string.Empty);
            foreach (var service in _pivot.Services)
            {
                var amount = _pivot.ColumnAmounts.GetValueOrDefault(service.ServiceItemId);
                table.Cell().Element(TotalCellStyle).AlignRight().Text(amount.ToString("N2"));
            }
            table.Cell().Element(TotalCellStyle).AlignRight().Text(_pivot.GrandAmount.ToString("N2"));

            // IGV y total (importe + IGV): etiqueta a la izquierda, monto en la columna de total.
            var labelSpan = (uint)(_pivot.Services.Count + 4);

            table.Cell().ColumnSpan(labelSpan).Element(SummaryCellStyle)
                .Text($"IGV ({_pivot.IgvRate * 100:0.##}%)").Bold();
            table.Cell().Element(SummaryCellStyle).AlignRight().Text(_pivot.IgvAmount.ToString("N2")).Bold();

            table.Cell().ColumnSpan(labelSpan).Element(GrandTotalCellStyle).Text("TOTAL (Importe + IGV)");
            table.Cell().Element(GrandTotalCellStyle).AlignRight().Text(_pivot.TotalWithIgv.ToString("N2"));

            static IContainer GrandTotalCellStyle(IContainer c) =>
                c.DefaultTextStyle(x => x.Bold())
                 .Background(Colors.Blue.Lighten4)
                 .BorderTop(1).BorderColor(Colors.Blue.Darken2)
                 .PaddingVertical(4).PaddingHorizontal(4);

            static IContainer CellStyle(IContainer c) =>
                c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingHorizontal(4);

            static IContainer TotalCellStyle(IContainer c) =>
                c.DefaultTextStyle(x => x.Bold())
                 .Background(Colors.Grey.Lighten3)
                 .BorderTop(1).BorderColor(Colors.Grey.Darken1)
                 .PaddingVertical(4).PaddingHorizontal(4);

            static IContainer SummaryCellStyle(IContainer c) =>
                c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingHorizontal(4);
        });
    }

    private void ComposeFooter(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().LineHorizontal(1).LineColor(Colors.Grey.Darken1);
            column.Item().PaddingTop(5).AlignRight().Text(text =>
            {
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        });
    }
}
