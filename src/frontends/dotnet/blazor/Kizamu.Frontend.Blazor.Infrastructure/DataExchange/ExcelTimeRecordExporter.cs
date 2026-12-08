using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Riok.Mapperly.Abstractions;
using ExcelTimeRecord = Kizamu.DataExchange.Templates.Spreadsheets.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// 利用者の作業記録を、指定された Excel ひな型を使って出力します。
/// </summary>
[Mapper]
public static partial class ExcelTimeRecordExporter
{
    /// <summary>
    /// 指定された Excel ひな型に作業記録を書き込み、出力先に保存します。
    /// </summary>
    /// <param name="records">出力する本人の作業記録。</param>
    /// <param name="template">利用者が指定した、Kizamu の項目を持つ Excel ひな型。</param>
    /// <param name="destination">完成したブックの保存先ストリーム。</param>
    public static void Export(IEnumerable<TimeRecord> records, Stream template, Stream destination)
    {
        using var workingTemplate = new MemoryStream();
        TimeRecord[] rows = [.. records];
        var preparedTemplate = PrepareTemplate(template, rows.Length, workingTemplate);

        using var workbook = KizamuDataBook.Open(preparedTemplate, allowMissingTargets: true);
        workbook.Replace(ToExportData(rows));
        workbook.SaveAs(destination);
    }

    /// <summary>
    /// 明細行が足りない場合は不足分を追加し、読み込み開始位置にそろえたひな型を返します。
    /// </summary>
    static Stream PrepareTemplate(
        Stream template,
        int recordCount,
        MemoryStream workingTemplate)
    {
        var input = PrepareInput(template, workingTemplate);
        if (ExcelTemplateRows.GetTimeRecordsCapacity(input.Stream) is { } table && recordCount > table.WritableRows)
        {
            ExcelTemplateRows.AddRows(input, table.TableName, recordCount - table.WritableRows, workingTemplate);
            workingTemplate.Position = 0;
            return workingTemplate;
        }

        input.Stream.Position = input.Position;
        return input.Stream;
    }

    /// <summary>
    /// ひな型を読み直せる入力ストリームと、最初に開く位置を用意します。
    /// </summary>
    static (Stream Stream, long Position) PrepareInput(Stream template, MemoryStream workingTemplate)
    {
        if (template.CanSeek)
        {
            return (template, template.Position);
        }

        template.CopyTo(workingTemplate);
        workingTemplate.Position = 0;
        return (workingTemplate, workingTemplate.Position);
    }

    /// <summary>
    /// 作業記録を、Excel ブックに書き込むデータへ変換します。
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapPropertyFromSource(nameof(KizamuDataData.TimeRecords))]
    [MapPropertyFromSource(nameof(KizamuDataData.Projects), Use = nameof(ToProjectRows))]
    private static partial KizamuDataData ToExportData(IEnumerable<TimeRecord> records);

    /// <summary>
    /// プロジェクトが指定された作業記録から、対応するプロジェクト表の行を取得します。
    /// </summary>
    static IEnumerable<Kizamu.DataExchange.Templates.Spreadsheets.Projects> ToProjectRows(IEnumerable<TimeRecord> records) =>
        from record in records
        let project = record.Project
        where project is not null
        select ToProjectRow(project);

    /// <summary>
    /// プロジェクトを、Excel のプロジェクト表の行へ変換します。
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial Kizamu.DataExchange.Templates.Spreadsheets.Projects ToProjectRow(Project project);

    /// <summary>
    /// 作業記録を、開始日時と終了日時を持つ明細行へ変換します。
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial ExcelTimeRecord ToRow(TimeRecord record);

    /// <summary>
    /// 日時を日本時間に換算し、オフセットを取り除いて Excel の日時値に変換します。
    /// </summary>
    [UserMapping(Default = true)]
    static DateTime ToExcelDateTime(DateTimeOffset timestamp) => timestamp.ToOffset(TimeSpan.FromHours(9)).DateTime;
}
