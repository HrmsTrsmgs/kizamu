using System.Globalization;
using Marimo.DocumentAsData;
using Marimo.SpreadsheetAsData;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

internal enum TimeRecordFileFormat
{
    Word,
    Excel,
}

internal static class TimeRecordFile
{
    /// <summary>一件用の形式へ作業記録一件を書き込みます。</summary>
    internal static void Write(Stream destination, TimeRecordFileFormat format, IReadOnlyCollection<TimeRecord> records)
    {
        var record = records.Single();
        var data = new TimeRecordFileData(record.StartedAt.ToString("O", CultureInfo.InvariantCulture), record.EndedAt!.Value.ToString("O", CultureInfo.InvariantCulture));

        if (format is TimeRecordFileFormat.Word)
        {
            using var template = OpenTemplate("TimeRecord.docx");
            using var document = Document.Open(template);
            document.Replace(data);
            document.SaveAs(destination);
            return;
        }

        using var workbookTemplate = OpenTemplate("TimeRecord.xlsx");
        using var workbook = Workbook.Open(workbookTemplate);
        var cells = workbook.Sheets["TimeRecords"].Cells;
        cells["A1"].Value = data.StartedAt;
        cells["B1"].Value = data.EndedAt;
        workbook.SaveAs(destination);
    }

    internal static IReadOnlyList<TimeRecord> Read(Stream source, TimeRecordFileFormat format)
    {
        var data = format is TimeRecordFileFormat.Word
            ? ReadWord(source)
            : ReadExcel(source);

        return [new TimeRecord(Guid.NewGuid(), DateTimeOffset.ParseExact(data.StartedAt, "O", CultureInfo.InvariantCulture), DateTimeOffset.ParseExact(data.EndedAt, "O", CultureInfo.InvariantCulture))];
    }

    static Stream OpenTemplate(string name) =>
        typeof(TimeRecordFile).Assembly.GetManifestResourceStream($"Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords.Templates.{name}")!;

    static TimeRecordFileData ReadWord(Stream source)
    {
        using var document = Document.Open(source);
        return document.Read<TimeRecordFileData>();
    }

    static TimeRecordFileData ReadExcel(Stream source)
    {
        using var workbook = Workbook.Open(source);
        var cells = workbook.Sheets["TimeRecords"].Cells;
        return new TimeRecordFileData((string)cells["A1"].Value, (string)cells["B1"].Value);
    }

    sealed class TimeRecordFileData(string startedAt, string endedAt)
    {
        public TimeRecordFileData()
            : this(string.Empty, string.Empty)
        {
        }

        public string StartedAt { get; set; } = startedAt;

        public string EndedAt { get; set; } = endedAt;
    }
}
