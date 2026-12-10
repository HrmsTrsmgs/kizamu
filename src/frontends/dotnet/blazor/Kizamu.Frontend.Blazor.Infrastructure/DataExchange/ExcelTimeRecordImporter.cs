using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// 指定された Excel ひな型から利用者の作業記録の日時を読み込みます。
/// 各行の「プロジェクト」列の名前から、作業記録の所属先のプロジェクトを作成します。
/// </summary>
public static class ExcelTimeRecordImporter
{
    static readonly TimeSpan JapanOffset = TimeSpan.FromHours(9);

    /// <summary>
    /// Excel ブックから作業記録を読み込みます。
    /// </summary>
    /// <param name="source">Kizamu の標準項目を持つ Excel ブック。</param>
    /// <returns>読み込んだ作業記録。開始日時が空欄の行は除外し、「プロジェクト」列が空欄の記録はプロジェクト未指定（<see langword="null"/>）にします。</returns>
    public static IEnumerable<TimeRecord> Import(Stream source)
    {
        using var workbook = KizamuDataBook.Open(source);

        return
        [
            .. from row in workbook.Read().TimeRecords
               where row.StartedAt is not null
               select new TimeRecord(
                   Guid.NewGuid(),
                   ToJapanTime(row.StartedAt.GetValueOrDefault()),
                   row.EndedAt is { } endedAt
                       ? ToJapanTime(endedAt)
                       : null,
                   row.ProjectName == ""
                       ? null
                       : new Project(row.ProjectName))
        ];
    }

    /// <summary>
    /// Excel の日時値を日本時間として解釈します。
    /// </summary>
    static DateTimeOffset ToJapanTime(DateTime value) => new(value, JapanOffset);
}
