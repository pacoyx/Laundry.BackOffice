using System.Globalization;
using System.Text.RegularExpressions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

/// <summary>
/// PDF de la guia de trabajo de Recepcion. La primera pagina replica el ticket termico que imprime
/// LaundryPrintWorker (TicketPrinterService.PrintMainTicket: mismo contenido, orden y enfasis, sin la
/// copia de control administrativo), en un rollo continuo de 80 mm. Si la guia tiene fotos, se agregan
/// debajo del ticket (mismo ancho), una tras otra, con su etapa y fecha.
/// </summary>
public class WorkGuidePdfDocument : IDocument
{
    // Equivalencias aproximadas de los tamanos de letra de la impresora termica (80 mm, 48 columnas).
    private const float FontNormal = 8f;          // Fuente A
    private const float FontSmall = 6.5f;         // Fuente B (64 columnas)
    private const float FontDoubleHeight = 11f;   // Doble alto
    private const float FontDouble = 14f;         // Doble ancho + doble alto

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
    // Negrita al inicio de cada linea legal: desde el comienzo hasta la primera palabra "dia(s)"/"hora(s)"
    // (p. ej. "Despues de 90 dias", "Despues de 48 horas"), solo si aparece en los primeros 40 caracteres.
    // Si la linea no tiene ese patron, va sin negrita.
    private static readonly Regex BoldLegalPrefix = new(@"^.{0,40}?\b(d[ií]as?|horas?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly PrintJobResponse _job;
    private readonly WorkGuideTicketHeader? _header;
    private readonly List<WorkGuidePdfPhoto> _photos;

    public WorkGuidePdfDocument(PrintJobResponse job, WorkGuideTicketHeader? header, List<WorkGuidePdfPhoto> photos)
    {
        _job = job;
        _header = header;
        _photos = photos;
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Guia {_job.SerieGuia}-{_job.NumeroGuia}",
        Author = _header?.CompanyName ?? string.Empty,
    };

    public void Compose(IDocumentContainer container)
    {
        // Un solo "recibo" de 80 mm de ancho y alto continuo (pensado para verse en el celular):
        // el ticket y, debajo, las fotos de la guia una tras otra.
        container.Page(page =>
        {
            page.ContinuousSize(80, Unit.Millimetre);
            page.MarginHorizontal(3, Unit.Millimetre);
            page.MarginVertical(4, Unit.Millimetre);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(FontNormal).FontColor(Colors.Black).LineHeight(1.15f));

            page.Content().Column(column =>
            {
                column.Item().Element(ComposeTicket);

                if (_photos.Count > 0)
                {
                    column.Item().PaddingTop(10).Element(ComposePhotos);
                }
            });
        });
    }

    // ----------------------------------------------------------------- Ticket

    private void ComposeTicket(IContainer container)
    {
        container.Column(column =>
        {
            // Encabezado de la empresa (centrado). Sin empresa activa no se muestra.
            if (_header is not null)
            {
                if (!string.IsNullOrWhiteSpace(_header.CompanyName))
                {
                    column.Item().AlignCenter().Text(_header.CompanyName).FontSize(FontDouble).Bold();
                }

                foreach (var line in new[] { _header.Address, _header.Phone, _header.Schedule, _header.Website })
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        column.Item().AlignCenter().Text(line).FontSize(FontSmall);
                    }
                }

                column.Item().Element(BlankLine);
            }

            // Datos de la guia
            column.Item().Text(text =>
            {
                text.Span("GUIA_N°: ");
                text.Span($"{_job.SerieGuia}-{_job.NumeroGuia}").Bold();
                text.Span($"  FECHA: {FormatDateTime(_job.FechaOperacion)}");
            });
            column.Item().Text($"CLIENTE: {_job.Cliente} / {FormatPhone(_job.TelefonoContacto)}");
            column.Item().Text($"ENTREGA:  {_job.FechaHoraEntrega.ToString("dd/MM/yyyy", Culture)} DESPUES DE 12PM");
            column.Item().Text($"CAJA:     {_job.Usuario}");
            column.Item().Element(BlankLine);

            column.Item().Element(ComposeItemsAndTotals);

            if (!string.IsNullOrWhiteSpace(_job.Observaciones))
            {
                column.Item().Element(BlankLine);
                column.Item().Text("OBSERVACIONES");
                column.Item().Text(_job.Observaciones);
            }

            if (!string.IsNullOrWhiteSpace(_job.MensajeAlertas))
            {
                column.Item().Element(BlankLine);
                column.Item().Text("ALERTAS");
                column.Item().Text(_job.MensajeAlertas);
            }

            // Lineas legales en fuente pequena, con la frase inicial en negrita
            var legalLines = _header?.LegalLines ?? [];
            if (legalLines.Count > 0)
            {
                column.Item().Element(BlankLine);
            }

            foreach (var legalLine in legalLines)
            {
                var boldPrefix = GetBoldLegalPrefix(legalLine);
                column.Item().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(FontSmall));
                    if (boldPrefix is not null)
                    {
                        text.Span(boldPrefix).Bold();
                        text.Span(legalLine[boldPrefix.Length..]);
                    }
                    else
                    {
                        text.Span(legalLine);
                    }
                });
            }

            column.Item().PaddingVertical(3).Element(DottedLine);
            if (_header is { ThanksMessage: var thanks } && !string.IsNullOrWhiteSpace(thanks))
            {
                column.Item().AlignCenter().Text(thanks);
            }

            // Sin copia de control, el ticket cierra con el nombre del cliente en grande
            column.Item().Element(BlankLine);
            column.Item().AlignCenter().Text(_job.Cliente.ToUpperInvariant()).FontSize(FontDouble);
        });
    }

    private void ComposeItemsAndTotals(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().Element(DashedLine);

            column.Item().Table(table =>
            {
                // Mismas proporciones que las columnas del ticket: Cant 6, Descripcion 26, P.unit 7, Total 9
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(6);
                    columns.RelativeColumn(26);
                    columns.RelativeColumn(7);
                    columns.RelativeColumn(9);
                });

                table.Header(header =>
                {
                    header.Cell().Text("Cant.").Bold();
                    header.Cell().Text("Descripcion").Bold();
                    header.Cell().AlignRight().Text("P.unit").Bold();
                    header.Cell().AlignRight().Text("Total").Bold();
                    header.Cell().ColumnSpan(4).Element(DashedLine);
                });

                for (var i = 0; i < _job.Detalles.Count; i++)
                {
                    var item = _job.Detalles[i];

                    table.Cell().Text(FormatAmount(item.Cant));
                    table.Cell().PaddingRight(2).Text(item.ProductName);
                    table.Cell().AlignRight().Text(FormatAmount(item.Precio));
                    table.Cell().AlignRight().Text(FormatAmount(item.Total));

                    if (!string.IsNullOrWhiteSpace(item.Observaciones))
                    {
                        table.Cell().ColumnSpan(4).Text($"Obs: {item.Observaciones}");
                    }

                    if (i < _job.Detalles.Count - 1)
                    {
                        table.Cell().ColumnSpan(4).Element(DashedLine);
                    }
                }
            });

            column.Item().Element(DashedLine);

            // Totales alineados a la derecha
            var tipoPagoLabel = GetTipoPagoLabel(_job.TipoPago);
            var tipoPagoPrefix = string.IsNullOrEmpty(tipoPagoLabel) ? "" : $"{tipoPagoLabel}| ";

            column.Item().AlignRight().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(110);
                    columns.ConstantColumn(45);
                });

                AddTotalRow(table, "Total:S/", _job.Total);
                AddTotalRow(table, $"{tipoPagoPrefix}A Cuenta:S/", _job.Acuenta);
                AddTotalRow(table, "Saldo:S/", _job.Saldo);
            });

            var showCancelado = _job.Saldo == 0;
            var showDelivery = _job.EsDelivery;

            if (showCancelado || showDelivery)
            {
                column.Item().PaddingTop(2).Row(row =>
                {
                    row.RelativeItem().Text(showDelivery ? "----- DELIVERY -----" : string.Empty)
                        .FontSize(FontDoubleHeight).Bold();
                    row.RelativeItem().AlignRight().Text(showCancelado ? "*** CANCELADO ***" : string.Empty)
                        .FontSize(FontDoubleHeight).Bold();
                });
            }
        });
    }

    private static void AddTotalRow(TableDescriptor table, string label, decimal amount)
    {
        table.Cell().AlignRight().Text(label);
        table.Cell().AlignRight().Text(FormatAmount(amount));
    }

    private static void BlankLine(IContainer container) => container.Height(FontNormal);

    private static void DashedLine(IContainer container) =>
        container.PaddingVertical(1.5f).LineHorizontal(0.6f).LineColor(Colors.Black).LineDashPattern([2.5f, 1.5f]);

    private static void DottedLine(IContainer container) =>
        container.LineHorizontal(0.8f).LineColor(Colors.Black).LineDashPattern([0.8f, 1.8f]);

    // ----------------------------------------------------------------- Fotos de la guia

    private void ComposePhotos(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().Element(DashedLine);
            column.Item().AlignCenter().Text($"FOTOS DE LA GUÍA {_job.SerieGuia}-{_job.NumeroGuia}").Bold();
            column.Item().Element(DashedLine);

            for (var i = 0; i < _photos.Count; i++)
            {
                var photo = _photos[i];

                // ShowEntire: la etiqueta y la foto nunca se separan ni se parten.
                column.Item().PaddingTop(4).ShowEntire().Column(photoColumn =>
                {
                    photoColumn.Item().Text($"{GetStageLabel(photo.Stage)} - {photo.TakenAt.ToString("dd/MM/yyyy HH:mm", Culture)}")
                        .Bold();
                    photoColumn.Item().PaddingTop(2).Image(photo.ImageBytes).FitWidth();
                });

                if (i < _photos.Count - 1)
                {
                    column.Item().PaddingTop(4).Element(DottedLine);
                }
            }
        });
    }

    // ----------------------------------------------------------------- Formatos (iguales al worker)

    private static string FormatDateTime(DateTime value) => value.ToString("dd/MM/yyyy HH:mm:ss", Culture);

    private static string FormatAmount(decimal value) => value.ToString("N2", Culture);

    private static string GetStageLabel(WorkGuideEvidenceStage stage) => stage switch
    {
        WorkGuideEvidenceStage.Recojo => "Recojo",
        WorkGuideEvidenceStage.Revision => "Revisión",
        WorkGuideEvidenceStage.Entrega => "Entrega",
        _ => stage.ToString()
    };

    private static string FormatPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return phone;
        }

        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 0)
        {
            return phone;
        }

        var groups = new List<string>();
        for (var i = 0; i < digits.Length; i += 3)
        {
            groups.Add(digits.Substring(i, Math.Min(3, digits.Length - i)));
        }

        return string.Join("-", groups);
    }

    private static string? GetBoldLegalPrefix(string legalLine)
    {
        var match = BoldLegalPrefix.Match(legalLine);
        return match.Success ? match.Value : null;
    }

    private static string GetTipoPagoLabel(string tipoPago)
    {
        return tipoPago switch
        {
            "SP" => string.Empty,
            "TA" => "Tarjeta",
            "QR" => "Yape",
            "EF" => "Efectivo",
            _ => tipoPago
        };
    }
}
