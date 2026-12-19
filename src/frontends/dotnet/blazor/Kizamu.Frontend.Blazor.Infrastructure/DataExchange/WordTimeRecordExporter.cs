using System.Globalization;
using Kizamu.DataExchange.Templates;
using Kizamu.Domain;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Exports the user's time records using their selected Word template.
/// </summary>
[Mapper]
public static partial class WordTimeRecordExporter
{
    /// <summary>
    /// Writes the user's time records to a Word document based on the selected template.
    /// </summary>
    /// <param name="records">The user's time records to export.</param>
    /// <param name="template">The readable stream containing the selected Word template.</param>
    /// <param name="destination">The writable stream that receives the Word document.</param>
    public static void Export(IEnumerable<TimeRecord> records, Stream template, Stream destination)
    {
        using var document = KizamuDataDocument.Open(template, allowMissingTargets: true);
        document.TimeRecords.Replace(records.Select(ToRow));
        document.SaveAs(destination);
    }

    /// <summary>
    /// Maps the timestamps to a Word row.
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapProperty(
        nameof(TimeRecord.EndedAt),
        nameof(KizamuDataDocument.TimeRecordsData.EndedAt),
        Use = nameof(ToOptionalTimestamp))]
    private static partial KizamuDataDocument.TimeRecordsData ToRow(TimeRecord record);

    /// <summary>
    /// Formats a timestamp for Word while retaining its offset.
    /// </summary>
    [UserMapping(Default = true)]
    static string ToTimestamp(DateTimeOffset timestamp) => timestamp.ToString("O", CultureInfo.InvariantCulture);

    /// <summary>
    /// Writes an empty string for the end timestamp of an ongoing record.
    /// </summary>
    static string ToOptionalTimestamp(DateTimeOffset? timestamp) =>
        timestamp is { } value ? ToTimestamp(value) : string.Empty;
}
