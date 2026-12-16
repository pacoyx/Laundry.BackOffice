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
        var totalsRow = lastDataRow + 1;
        WriteTotalsRow(sheet, pivot, totalsRow);
        // Una fila en blanco de separación y luego el bloque de valorización.
        WriteValuationRows(sheet, pivot, totalsRow + 2);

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

    // Cantidad total / Precio unitario (tarifa del cliente) / Importe, debajo de la fila TOTAL.
    private static void WriteValuationRows(IXLWorksheet sheet, ValuationReportPivotDto pivot, int startRow)
    {
        var quantityRow = startRow;
        var priceRow = startRow + 1;
        var amountRow = startRow + 2;

        sheet.Cell(quantityRow, 1).Value = "Cantidad total";
        sheet.Cell(quantityRow, 1).Style.Font.Bold = true;
        sheet.Cell(priceRow, 1).Value = "Precio unitario";
        sheet.Cell(priceRow, 1).Style.Font.Bold = true;

        var amountLabelCell = sheet.Cell(amountRow, 1);
        amountLabelCell.Value = "Importe";
        amountLabelCell.Style.Font.Bold = true;
        amountLabelCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
        sheet.Cell(amountRow, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
        sheet.Cell(amountRow, SiteColumn).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
        sheet.Cell(amountRow, AreaColumn).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");

        var column = FirstServiceColumn;
        foreach (var service in pivot.Services)
        {
            var quantityCell = sheet.Cell(quantityRow, column);
            quantityCell.Value = pivot.ColumnTotals.GetValueOrDefault(service.ServiceItemId);
            quantityCell.Style.NumberFormat.Format = "#,##0.00";

            var priceCell = sheet.Cell(priceRow, column);
            var unitPrice = pivot.ColumnUnitPrices.GetValueOrDefault(service.ServiceItemId);
            if (unitPrice is decimal price)
            {
                priceCell.Value = price;
                priceCell.Style.NumberFormat.Format = "#,##0.00";
            }
            else
            {
                priceCell.Value = "—";
                priceCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }

            var amountCell = sheet.Cell(amountRow, column);
            amountCell.Value = pivot.ColumnAmounts.GetValueOrDefault(service.ServiceItemId);
            amountCell.Style.NumberFormat.Format = "#,##0.00";
            amountCell.Style.Font.Bold = true;
            amountCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");

            column++;
        }

        var grandQuantityCell = sheet.Cell(quantityRow, column);
        grandQuantityCell.Value = pivot.GrandTotal;
        grandQuantityCell.Style.NumberFormat.Format = "#,##0.00";
        grandQuantityCell.Style.Font.Bold = true;

        var grandAmountCell = sheet.Cell(amountRow, column);
        grandAmountCell.Value = pivot.GrandAmount;
        grandAmountCell.Style.NumberFormat.Format = "#,##0.00";
        grandAmountCell.Style.Font.Bold = true;
        grandAmountCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");

        // IGV y total (importe + IGV): solo en la columna de total, debajo del importe.
        var totalColumn = column;
        var igvRow = amountRow + 1;
        var totalRow = amountRow + 2;

        var igvLabelCell = sheet.Cell(igvRow, 1);
        igvLabelCell.Value = $"IGV ({pivot.IgvRate * 100:0.##}%)";
        igvLabelCell.Style.Font.Bold = true;

        var igvAmountCell = sheet.Cell(igvRow, totalColumn);
        igvAmountCell.Value = pivot.IgvAmount;
        igvAmountCell.Style.NumberFormat.Format = "#,##0.00";
        igvAmountCell.Style.Font.Bold = true;

        var totalLabelCell = sheet.Cell(totalRow, 1);
        totalLabelCell.Value = "Total (Importe + IGV)";
        totalLabelCell.Style.Font.Bold = true;

        var totalAmountCell = sheet.Cell(totalRow, totalColumn);
        totalAmountCell.Value = pivot.TotalWithIgv;
        totalAmountCell.Style.NumberFormat.Format = "#,##0.00";
        totalAmountCell.Style.Font.Bold = true;

        foreach (var cell in new[] { totalLabelCell, totalAmountCell })
        {
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#BDD7EE");
        }
        sheet.Range(totalRow, 1, totalRow, totalColumn).Style.Border.TopBorder = XLBorderStyleValues.Thin;
    }
}
