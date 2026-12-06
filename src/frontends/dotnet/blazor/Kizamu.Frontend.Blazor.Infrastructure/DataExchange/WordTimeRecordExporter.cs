using System.Globalization;
using Kizamu.DataExchange.Templates;
using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Exports the user's time records using their selected Word template.
/// </summary>
public static class WordTimeRecordExporter
{
    /// <summary>
    /// Writes the user's time records to a Word document based on the selected template.
    /// </summary>
    /// <param name="records">The user's time records to export.</param>
    /// <param name="template">The readable stream containing the selected Word template.</param>
    /// <param name="destination">The writable stream that receives the Word document.</param>
    public static void Export(IEnumerable<TimeRecord> records, Stream template, Stream destination)
    {
        using var document = KizamuDataDocument.Open(template);
        document.TimeRecords.Replace(records.Select(record => new KizamuDataDocument.TimeRecordsData
        {
            StartedAt = record.StartedAt.ToString("O", CultureInfo.InvariantCulture),
        }));
        document.SaveAs(destination);
    }
}
