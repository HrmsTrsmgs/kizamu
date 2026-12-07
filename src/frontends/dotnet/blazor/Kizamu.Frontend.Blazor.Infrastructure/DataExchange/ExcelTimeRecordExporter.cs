using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Marimo.SpreadsheetAsData;
using Riok.Mapperly.Abstractions;
using ExcelTimeRecord = Kizamu.DataExchange.Templates.Spreadsheets.TimeRecords;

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
        using var originalWorkbook = KizamuDataBook.Open(input, allowMissingTargets: true);
        var timeRecordsTable = FindTimeRecordsTable(originalWorkbook);
        var rows = timeRecordsTable is null ? null : records.ToArray();
        using var expandedTemplate =
            ExpandTemplateIfNeeded(
                originalWorkbook,
                input,
                templatePosition,
                timeRecordsTable,
                rows?.Length ?? 0);

        using var expandedWorkbook = expandedTemplate is null ? null : KizamuDataBook.Open(expandedTemplate, allowMissingTargets: true);
        var workbook = expandedWorkbook ?? originalWorkbook;
        if (rows is not null)
        {
            workbook.Replace(ToExportData(rows));
        }
        workbook.SaveAs(destination);
    }

    /// <summary>
    /// Finds the single table that maps to the time records using the AsData name rules.
    /// </summary>
    static Table? FindTimeRecordsTable(Workbook workbook) =>
        workbook.Tables.SingleOrDefault(
            it => it.Name.ToCSharpIdentifier() == nameof(KizamuDataBook.TimeRecords));

    /// <summary>
    /// Expands the template when its time record table cannot hold all records.
    /// </summary>
    /// <returns>The expanded template, or <see langword="null"/> if the original workbook can still be used.</returns>
    /// <remarks>Releases the original workbook before rereading the template for row insertion.</remarks>
    static MemoryStream? ExpandTemplateIfNeeded(
        Workbook originalWorkbook,
        Stream input,
        long templatePosition,
        Table? timeRecordsTable,
        int recordCount)
    {
        if (timeRecordsTable is null)
        {
            return null;
        }

        var rowsToAdd = recordCount - timeRecordsTable.Rows.Count();
        if (rowsToAdd <= 0)
        {
            return null;
        }

        var tableName = timeRecordsTable.Name;
        originalWorkbook.Dispose();
        input.Position = templatePosition;

        var expandedTemplate = new MemoryStream();
        try
        {
            ExcelTemplateRows.Insert(input, tableName, rowsToAdd, expandedTemplate);
            expandedTemplate.Position = 0;
            return expandedTemplate;
        }
        catch
        {
            expandedTemplate.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Maps the records to the compatible template's time record table.
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapPropertyFromSource(nameof(TimeRecordExportData.TimeRecords))]
    private static partial TimeRecordExportData ToExportData(IEnumerable<TimeRecord> records);
    /// <summary>
    /// Maps the record timestamps to the date values used in Excel.
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial ExcelTimeRecord ToRow(TimeRecord record);

    /// <summary>
    /// Keeps the timestamp's clock time as an Excel date value.
    /// </summary>
    [UserMapping(Default = true)]
    static DateTime ToExcelDateTime(DateTimeOffset timestamp) => timestamp.DateTime;

    /// <summary>
    /// Limits workbook replacement to the time record table.
    /// </summary>
    sealed class TimeRecordExportData
    {
        /// <summary>
        /// Gets or sets the generated rows to write to the time record table.
        /// </summary>
        public IEnumerable<ExcelTimeRecord> TimeRecords { get; set; } = [];
    }
}
