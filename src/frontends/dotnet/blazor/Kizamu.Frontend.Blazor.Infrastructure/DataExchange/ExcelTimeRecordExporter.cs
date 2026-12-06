using ClosedXML.Excel;
using Kizamu.Domain;
using Marimo.SpreadsheetAsData;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Exports the user's time records using their selected Excel template.
/// </summary>
[Mapper]
public static partial class ExcelTimeRecordExporter
{
    /// <summary>
    /// Writes the user's time records to a workbook based on the selected template.
    /// </summary>
    /// <param name="records">The user's time records to include in the workbook.</param>
    /// <param name="template">The selected compatible Excel template.</param>
    /// <param name="destination">The stream that receives the resulting workbook.</param>
    public static void Export(IEnumerable<TimeRecord> records, Stream template, Stream destination)
    {
        using var seekableTemplate = template.CanSeek ? null : new MemoryStream();
        if (seekableTemplate is not null)
        {
            template.CopyTo(seekableTemplate);
            seekableTemplate.Position = 0;
        }

        var input = seekableTemplate ?? template;
        var templatePosition = input.Position;
        if (!TryPrepareAdditionalRows(input, records, destination, out var rows, out var rowsToAdd, out var timeRecordsTableName))
        {
            return;
        }

        input.Position = templatePosition;
        using var adjustedTemplate = new MemoryStream();
        InsertTableRows(input, timeRecordsTableName, rowsToAdd, adjustedTemplate);

        adjustedTemplate.Position = 0;
        using var expandedWorkbook = Workbook.Open(adjustedTemplate);
        ReplaceRows(expandedWorkbook, rows, destination);
    }

    /// <summary>
    /// Determines whether the template needs additional detail rows and writes directly when it does not.
    /// </summary>
    static bool TryPrepareAdditionalRows(Stream input, IEnumerable<TimeRecord> records, Stream destination,
        out IEnumerable<TimeRecord> rows, out int rowsToAdd, out string timeRecordsTableName)
    {
        rows = records;
        rowsToAdd = 0;
        timeRecordsTableName = string.Empty;
        using (var workbook = Workbook.Open(input))
        {
            var timeRecordsTable = workbook.Tables.SingleOrDefault(
                it => it.Name.ToCSharpIdentifier() == nameof(TimeRecordExportData.TimeRecords));
            if (timeRecordsTable is null)
            {
                ReplaceRows(workbook, records, destination);
                return false;
            }

            var materializedRows = records.ToArray();
            rowsToAdd = materializedRows.Length - timeRecordsTable.Rows.Count();
            if (rowsToAdd <= 0)
            {
                ReplaceRows(workbook, materializedRows, destination);
                return false;
            }

            rows = materializedRows;
            timeRecordsTableName = timeRecordsTable.Name;
        }

        return true;
    }

    /// <summary>
    /// Extends the template table below its last detail row and saves the expanded template.
    /// </summary>
    static void InsertTableRows(Stream template, string tableName, int rowsToAdd, Stream destination)
    {
        using var workbook = new XLWorkbook(template);
        var table = workbook.Table(tableName, StringComparison.Ordinal);
        table.DataRange.LastRow().InsertRowsBelow(rowsToAdd);
        workbook.SaveAs(destination);
    }

    /// <summary>
    /// Writes the generated row data to an already opened compatible workbook.
    /// </summary>
    static void ReplaceRows(Workbook workbook, IEnumerable<TimeRecord> records, Stream destination)
    {
        workbook.Replace(new TimeRecordExportData
        {
            TimeRecords = records.Select(ToRow),
        });
        workbook.SaveAs(destination);
    }

    /// <summary>
    /// Maps the record timestamps to the date values used in Excel.
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial TimeRecordExportRow ToRow(TimeRecord record);

    /// <summary>
    /// Keeps the timestamp's clock time as an Excel date value.
    /// </summary>
    [UserMapping(Default = true)]
    static DateTime ToExcelDateTime(DateTimeOffset timestamp) => timestamp.DateTime;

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
