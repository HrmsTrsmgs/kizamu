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
        var input = PrepareInput(template, workingTemplate);
        var workbook = KizamuDataBook.Open(input.Stream, allowMissingTargets: true);
        try
        {
            if (ExcelTemplateRows.GetTimeRecordsCapacity(workbook) is { } capacity)
            {
                TimeRecord[] rows = [.. records];
                var missingRows = rows.Length - capacity.WritableRows;
                if (missingRows > 0)
                {
                    workbook.Dispose();
                    ExcelTemplateRows.AddRows(input, capacity.TableName, missingRows, workingTemplate);
                    workbook = KizamuDataBook.Open(workingTemplate, allowMissingTargets: true);
                }

                workbook.Replace(new KizamuDataData { TimeRecords = rows.Select(ToRow) });
            }

            workbook.SaveAs(destination);
        }
        finally
        {
            workbook.Dispose();
        }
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
    /// 作業記録を、開始日時と終了日時を持つ明細行へ変換します。
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial ExcelTimeRecord ToRow(TimeRecord record);

    /// <summary>
    /// 記録時の日時を保ち、UTC オフセットを取り除いて Excel の日時値に変換します。
    /// </summary>
    [UserMapping(Default = true)]
    static DateTime ToExcelDateTime(DateTimeOffset timestamp) => timestamp.DateTime;
}
