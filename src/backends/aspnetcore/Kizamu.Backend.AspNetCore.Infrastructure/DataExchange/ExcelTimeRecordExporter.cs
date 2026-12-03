using Kizamu.Domain;
using ClosedXML.Excel;
using Kizamu.DataExchange.Templates.Spreadsheets;
using SpreadsheetTimeRecord = Kizamu.DataExchange.Templates.Spreadsheets.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.DataExchange;

/// <summary>標準Excelひな型を使って作業記録を出力します。</summary>
internal static class ExcelTimeRecordExporter
{
    internal static void Export(IEnumerable<TimeRecord> records, Stream destination)
    {
        var templatePath = Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx");
        var rows = records
            .Select(record => new SpreadsheetTimeRecord
            {
                StartedAt = record.StartedAt.ToString("O"),
                EndedAt = record.EndedAt?.ToString("O") ?? string.Empty,
            })
            .ToArray();

        using var adjustedTemplate = new MemoryStream();
        using (var template = File.OpenRead(templatePath))
        using (var workbook = new XLWorkbook(template))
        {
            var table = workbook.Worksheet("作業記録").Table("TimeRecords");
            if (rows.Length > 1)
            {
                table.DataRange.LastRow().InsertRowsBelow(rows.Length - 1);
            }

            workbook.SaveAs(adjustedTemplate);
        }

        adjustedTemplate.Position = 0;
        using var book = KizamuDataBook.Open(adjustedTemplate);
        book.TimeRecords.Replace(rows);
        book.SaveAs(destination);
    }
}
