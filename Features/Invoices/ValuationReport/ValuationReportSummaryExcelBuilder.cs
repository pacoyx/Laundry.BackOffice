using ClosedXML.Excel;

public static class ValuationReportSummaryExcelBuilder
{
    // Columna 1 = Fecha, 2 = Guía física, 3 = Sede, 4 = Área; los servicios empiezan en la 5.
    private const int SiteColumn = 3;
    private const int AreaColumn = 4;
    private const int FirstServiceColumn = 5;

    public static byte[] Build(
        ValuationReportPivotDto pivot,
        string customerName,
        ValuationReportFilter filter,
        string? siteName = null,
        string? areaName = null)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Valorizacion");

        var infoRow = 1;
        WriteInfoRow(sheet, infoRow++, "Cliente:", customerName);
        WriteInfoRow(sheet, infoRow++, "Periodo:", $"{filter.FromDate:dd/MM/yyyy} - {filter.ToDate:dd/MM/yyyy}");

        if (filter.CustomerSiteId.HasValue)
        {
            WriteInfoRow(sheet, infoRow++, "Sede:", siteName ?? "-");
        }

        if (filter.CustomerAreaId.HasValue)
        {
            WriteInfoRow(sheet, infoRow++, "Área:", areaName ?? "-");
        }

        // Una fila en blanco entre el bloque de filtros y la tabla (sin filtros: cabecera en la fila 4, como antes).
        var headerRow = infoRow + 1;
        WriteHeader(sheet, pivot, headerRow);
        var lastDataRow = WriteRows(sheet, pivot, headerRow + 1);
        WriteTotalsRow(sheet, pivot, lastDataRow + 1);

        sheet.SheetView.FreezeRows(headerRow);
        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteInfoRow(IXLWorksheet sheet, int row, string label, string value)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 1).Style.Font.Bold = true;
        sheet.Cell(row, 2).Value = value;
    }

    private static void WriteHeader(IXLWorksheet sheet, ValuationReportPivotDto pivot, int row)
    {
        var dateCell = sheet.Cell(row, 1);
        dateCell.Value = "Fecha";
        dateCell.Style.Font.Bold = true;
        dateCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#BDD7EE");

        var guideCell = sheet.Cell(row, 2);
        guideCell.Value = "Guía física";
        guideCell.Style.Font.Bold = true;
        guideCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#BDD7EE");

        var siteCell = sheet.Cell(row, SiteColumn);
        siteCell.Value = "Sede";
        siteCell.Style.Font.Bold = true;
        siteCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#BDD7EE");

        var areaCell = sheet.Cell(row, AreaColumn);
        areaCell.Value = "Área";
        areaCell.Style.Font.Bold = true;
        areaCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#BDD7EE");

        var column = FirstServiceColumn;
        foreach (var service in pivot.Services)
        {
            var cell = sheet.Cell(row, column);
            cell.Value = service.ServiceName;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#BDD7EE");
            column++;
        }

        var totalCell = sheet.Cell(row, column);
        totalCell.Value = "Total";
        totalCell.Style.Font.Bold = true;
        totalCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#BDD7EE");
    }

    private static int WriteRows(IXLWorksheet sheet, ValuationReportPivotDto pivot, int startRow)
    {
        var currentRow = startRow;

        foreach (var row in pivot.Rows)
        {
            sheet.Cell(currentRow, 1).Value = row.Date;
            sheet.Cell(currentRow, 1).Style.DateFormat.Format = "dd/MM/yyyy";
            sheet.Cell(currentRow, 2).Value = row.PhysicalGuideNumber ?? "—";
            sheet.Cell(currentRow, SiteColumn).Value = row.CustomerSiteName ?? string.Empty;
            sheet.Cell(currentRow, AreaColumn).Value = row.CustomerAreaName ?? string.Empty;

            var column = FirstServiceColumn;
            foreach (var service in pivot.Services)
            {
                var value = row.QuantitiesByServiceItemId.GetValueOrDefault(service.ServiceItemId);
                var cell = sheet.Cell(currentRow, column);
                cell.Value = value;
                cell.Style.NumberFormat.Format = "#,##0.00";
                column++;
            }

            var totalCell = sheet.Cell(currentRow, column);
            totalCell.Value = row.RowTotal;
            totalCell.Style.NumberFormat.Format = "#,##0.00";
            totalCell.Style.Font.Bold = true;

            currentRow++;
        }

        return currentRow - 1;
    }

    private static void WriteTotalsRow(IXLWorksheet sheet, ValuationReportPivotDto pivot, int row)
    {
        var labelCell = sheet.Cell(row, 1);
        labelCell.Value = "TOTAL";
        labelCell.Style.Font.Bold = true;
        labelCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
        sheet.Cell(row, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
        sheet.Cell(row, SiteColumn).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
        sheet.Cell(row, AreaColumn).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");

        var column = FirstServiceColumn;
        foreach (var service in pivot.Services)
        {
            var cell = sheet.Cell(row, column);
            cell.Value = pivot.ColumnTotals.GetValueOrDefault(service.ServiceItemId);
            cell.Style.NumberFormat.Format = "#,##0.00";
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
            column++;
        }

        var grandTotalCell = sheet.Cell(row, column);
        grandTotalCell.Value = pivot.GrandTotal;
        grandTotalCell.Style.NumberFormat.Format = "#,##0.00";
        grandTotalCell.Style.Font.Bold = true;
        grandTotalCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
    }
}
