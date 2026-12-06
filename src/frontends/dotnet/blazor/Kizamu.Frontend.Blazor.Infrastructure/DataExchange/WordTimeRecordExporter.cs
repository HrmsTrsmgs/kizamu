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
    /// Supplies the culture used for round-trip timestamps in Word documents.
    /// </summary>
    [FormatProvider]
    static CultureInfo InvariantCulture => CultureInfo.InvariantCulture;

    /// <summary>
    /// Writes the user's time records to a Word document based on the selected template.
    /// </summary>
    /// <param name="records">The user's time records to export.</param>
    /// <param name="template">The readable stream containing the selected Word template.</param>
    /// <param name="destination">The writable stream that receives the Word document.</param>
    public static void Export(IEnumerable<TimeRecord> records, Stream template, Stream destination)
    {
        using var document = KizamuDataDocument.Open(template);
        document.TimeRecords.Replace(records.Select(ToRow));
        document.SaveAs(destination);
    }

    /// <summary>
    /// Maps the timestamps to a Word row, preserving the row type's default empty string for an ongoing record.
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapProperty(
        nameof(TimeRecord.StartedAt),
        nameof(KizamuDataDocument.TimeRecordsData.StartedAt),
        StringFormat = "O",
        FormatProvider = nameof(InvariantCulture))]
    [MapProperty(
        nameof(TimeRecord.EndedAt),
        nameof(KizamuDataDocument.TimeRecordsData.EndedAt),
        Use = nameof(ToTimestamp))]
    private static partial KizamuDataDocument.TimeRecordsData ToRow(TimeRecord record);

    /// <summary>
    /// Formats a nullable timestamp using the round-trip format and invariant culture.
    /// </summary>
    static string ToTimestamp(DateTimeOffset? timestamp) =>
        timestamp?.ToString("O", InvariantCulture) ?? string.Empty;
}
