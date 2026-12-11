using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using TimeRecordRow = Kizamu.DataExchange.Templates.Spreadsheets.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Kizamu の標準項目を持つ記入済みの Excel ブックから、利用者の作業記録を日時と所属先のプロジェクトとともに読み込みます。
/// </summary>
public static class ExcelTimeRecordImporter
{
    /// <summary>
    /// Excel の日時値を解釈するときに使う日本時間の時差です。
    /// </summary>
    static readonly TimeSpan japanOffset = TimeSpan.FromHours(9);

    /// <summary>
    /// Excel ブックから作業記録を読み込みます。
    /// </summary>
    /// <param name="source">Kizamu の標準項目を持つ Excel ブック。</param>
    /// <returns>読み込んだ作業記録。開始日時が空欄の行は除外し、「プロジェクト」列が空欄の記録はプロジェクト未指定（<see langword="null"/>）にします。同じ名前のプロジェクトは同じインスタンスを共有します。</returns>
    public static IEnumerable<TimeRecord> Import(Stream source)
    {
        using var workbook = KizamuDataBook.Open(source);

        TimeRecordRow[] rows =
            [
                .. from row in workbook.Read().TimeRecords
                   where row.StartedAt is not null
                   select row
            ];
        var projectsByName = CreateProjectsByName(from row in rows select row.ProjectName);

        return
            [
                .. from row in rows
                   select new TimeRecord(
                       Guid.NewGuid(),
                       ToJapanTime(row.StartedAt.GetValueOrDefault()),
                       row.EndedAt is { } endedAt
                           ? ToJapanTime(endedAt)
                           : null,
                       row.ProjectName == ""
                           ? null
                           : projectsByName[row.ProjectName])
            ];
    }

    /// <summary>
    /// 指定された名前ごとに <see cref="Project"/> を1つ作成し、プロジェクト名からそのインスタンスを引ける対応表を返します。
    /// </summary>
    /// <param name="names">プロジェクト名の列。同じ名前が複数あっても、対応表には1つのインスタンスだけを作成します。</param>
    /// <returns>プロジェクト名から、その名前で作成した <see cref="Project"/> への対応表。</returns>
    static Dictionary<string, Project> CreateProjectsByName(IEnumerable<string> names) =>
        names
            .Distinct()
            .ToDictionary(name => name, name => new Project(name));

    /// <summary>
    /// Excel の日時値を日本時間として解釈します。
    /// </summary>
    /// <param name="value">Excel に記録されている日本時間の日時値。</param>
    /// <returns>日本時間の時差を持つ日時。</returns>
    static DateTimeOffset ToJapanTime(DateTime value) => new(value, japanOffset);
}
