using ClosedXML.Excel;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Expands detail rows in an Excel template while preserving their formatting.
/// </summary>
static class ExcelTemplateRows
{
    /// <summary>
    /// Inserts rows below the table's last detail row and saves the expanded template.
    /// </summary>
    public static void Insert(Stream template, string tableName, int rowsToAdd, Stream destination)
    {
        using var workbook = new XLWorkbook(template);
        var table = workbook.Table(tableName, StringComparison.Ordinal);
        table.DataRange.LastRow().InsertRowsBelow(rowsToAdd);
        workbook.SaveAs(destination);
    }
}
