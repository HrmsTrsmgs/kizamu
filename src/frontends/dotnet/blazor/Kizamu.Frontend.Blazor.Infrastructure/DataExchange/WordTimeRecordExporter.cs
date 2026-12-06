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
    /// Maps the start timestamp to a Word row whose end timestamp uses the row type's default empty string.
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapperIgnoreTarget(nameof(KizamuDataDocument.TimeRecordsData.EndedAt))]
    [MapProperty(
        nameof(TimeRecord.StartedAt),
        nameof(KizamuDataDocument.TimeRecordsData.StartedAt),
        StringFormat = "O",
        FormatProvider = nameof(InvariantCulture))]
    private static partial KizamuDataDocument.TimeRecordsData ToRow(TimeRecord record);
}
