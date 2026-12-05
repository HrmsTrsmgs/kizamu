using Kizamu.Domain;
using Marimo.SpreadsheetAsData;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Exports the user's time records using their selected Excel template.
/// </summary>
public static class ExcelTimeRecordExporter
{
    /// <summary>
    /// Writes the user's time records to a workbook based on the selected template.
    /// </summary>
    /// <param name="records">The user's time records to include in the workbook.</param>
    /// <param name="template">The selected compatible Excel template.</param>
    /// <param name="destination">The stream that receives the resulting workbook.</param>
    public static void Export(IEnumerable<TimeRecord> records, Stream template, Stream destination)
    {
        using var workbook = Workbook.Open(template);
        workbook.Replace(new TimeRecordExportData
        {
            TimeRecords = records.Select(record => new TimeRecordExportRow
            {
                StartedAt = record.StartedAt.DateTime,
                EndedAt = record.EndedAt?.DateTime,
            }),
        });
        workbook.SaveAs(destination);
    }

    /// <summary>
    /// Maps exported records to the compatible template's time record table.
    /// </summary>
    sealed class TimeRecordExportData
    {
        /// <summary>
        /// Gets or sets the time record rows written to the workbook.
        /// </summary>
        public IEnumerable<TimeRecordExportRow> TimeRecords { get; set; } = [];
    }

    /// <summary>
    /// Maps an exported record to columns in the compatible template.
    /// </summary>
    sealed class TimeRecordExportRow
    {
        /// <summary>
        /// Gets or sets the record start time as an Excel date value.
        /// </summary>
        [SpreadsheetName("開始日時")]
        public DateTime StartedAt { get; set; }

        /// <summary>
        /// Gets or sets the record end time as an Excel date value.
        /// </summary>
        [SpreadsheetName("終了日時")]
        public DateTime? EndedAt { get; set; }
    }
}
