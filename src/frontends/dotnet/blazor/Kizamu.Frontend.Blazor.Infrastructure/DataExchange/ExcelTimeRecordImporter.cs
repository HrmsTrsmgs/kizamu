using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// 指定された Excel ひな型から利用者の作業記録の開始日時を読み込みます。
/// 終了日時とプロジェクトは現時点では復元しません。
/// </summary>
public static class ExcelTimeRecordImporter
{
    /// <summary>
    /// Excel ブックから作業記録を読み込みます。
    /// </summary>
    /// <param name="source">Kizamu の標準項目を持つ Excel ブック。</param>
    /// <returns>読み込んだ作業記録。</returns>
    public static IEnumerable<TimeRecord> Import(Stream source)
    {
        using var workbook = KizamuDataBook.Open(source);

        return
        [
            .. from row in workbook.Read().TimeRecords
               select TimeRecord.Start(new DateTimeOffset(row.StartedAt, TimeSpan.FromHours(9)))
        ];
    }
}
