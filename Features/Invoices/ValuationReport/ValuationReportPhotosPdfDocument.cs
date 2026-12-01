using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

public class ValuationReportPhotosPdfDocument : IDocument
{
    private const int PhotosPerPage = 2;

    // A4 (842 pt) - márgenes (60) - encabezado (~95) - pie (~20) deja ~665 pt de contenido.
    // Cada foto ocupa etiqueta (~14) + 4 + imagen + 10 de separación: con 285 pt de imagen
    // entran 2 por página con holgura (antes 330 pt no cabían y salía 1 por página).
    private const float PhotoHeight = 285;

    private readonly List<ValuationReportPhotoItem> _photos;
    private readonly string _customerName;
    private readonly ValuationReportFilter _filter;
    private readonly byte[]? _logoImage;
    private readonly string? _siteName;
    private readonly string? _areaName;
    private readonly DateTime _generatedAt;

    public ValuationReportPhotosPdfDocument(
        List<ValuationReportPhotoItem> photos,
        string customerName,
        ValuationReportFilter filter,
        byte[]? logoImage = null,
        string? siteName = null,
        string? areaName = null)
    {
        _photos = photos;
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
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(x => x.FontSize(9));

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
                    col.Item().AlignCenter().Text("VALORIZACIÓN DEL MES - EVIDENCIA FOTOGRÁFICA DE GUÍAS").FontSize(14).Bold();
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

            // Solo si se filtró por sede/área: una línea más (~12 pt); siguen entrando 2 fotos por página.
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
        container.Column(column =>
        {
            if (_photos.Count == 0)
            {
                column.Item().PaddingTop(40).AlignCenter()
                    .Text("No se encontraron fotos de guía física en el periodo seleccionado.").Italic();
                return;
            }

            for (var i = 0; i < _photos.Count; i++)
            {
                var photo = _photos[i];

                // ShowEntire: la etiqueta y su foto nunca se separan entre páginas.
                column.Item().PaddingBottom(10).ShowEntire().Column(photoColumn =>
                {
                    // Se muestra el número de la guía física (el que conoce el cliente), no el interno.
                    var guia = string.IsNullOrWhiteSpace(photo.PhysicalGuideNumber) ? "—" : photo.PhysicalGuideNumber.Trim();
                    var label = $"Guía física: {guia}    Fecha: {photo.PickupDate:dd/MM/yyyy}";
                    if (!string.IsNullOrWhiteSpace(photo.CustomerSiteName))
                    {
                        label += $"    Sede: {photo.CustomerSiteName.Trim()}";
                        if (!string.IsNullOrWhiteSpace(photo.CustomerAreaName))
                        {
                            label += $" / {photo.CustomerAreaName.Trim()}";
                        }
                    }

                    // ClampLines(1): la etiqueta nunca envuelve a 2 líneas (se recorta con "…") para no
                    // alterar la altura calculada y que sigan entrando 2 fotos por página.
                    photoColumn.Item().Text(label).Bold().FontSize(10).ClampLines(1);
                    photoColumn.Item().PaddingTop(4).Height(PhotoHeight).Image(photo.ImageBytes).FitArea();
                });

                var isLastOfPage = (i + 1) % PhotosPerPage == 0;
                var isLastOverall = i == _photos.Count - 1;
                if (isLastOfPage && !isLastOverall)
                {
                    column.Item().PageBreak();
                }
            }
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
