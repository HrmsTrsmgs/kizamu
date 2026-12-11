using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using ProjectRow = Kizamu.DataExchange.Templates.Spreadsheets.Projects;
using TimeRecordRow = Kizamu.DataExchange.Templates.Spreadsheets.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Kizamu の標準項目を持つ記入済みの Excel ブックから、利用者の作業記録を日時と所属先のプロジェクトとともに読み込みます。
/// </summary>
public static class ExcelTimeRecordImporter
{
    /// <summary>
    /// Excel ブックから作業記録を読み込みます。
    /// </summary>
    /// <param name="source">Kizamu の標準項目を持つ Excel ブック。</param>
    /// <returns>読み込んだ作業記録。開始日時が空欄の行は除外し、「プロジェクト番号」列が空欄の記録はプロジェクト未指定（<see langword="null"/>）にします。同じ番号のプロジェクトは同じインスタンスを共有します。</returns>
    public static IReadOnlyList<TimeRecord> Import(Stream source)
    {
        using var workbook = KizamuDataBook.Open(source);
        var data = workbook.Read();

        TimeRecordRow[] rows =
            [
                .. from row in data.TimeRecords
                   where row.StartedAt is not null
                   select row
            ];
        var projectsByNumber = CreateProjectsByNumber(data.Projects);

        return
            [
                .. from row in rows
                   select new TimeRecord(
                       Guid.NewGuid(),
                       ToJapanTime(row.StartedAt.GetValueOrDefault()),
                       row.EndedAt is { } endedAt
                           ? ToJapanTime(endedAt)
                           : null,
                       row.ProjectNumber == ""
                           ? null
                           : projectsByNumber[row.ProjectNumber])
            ];
    }

    /// <summary>
    /// プロジェクト表の番号ごとに <see cref="Project"/> を1つ作成し、番号からそのインスタンスを引ける対応表を返します。
    /// </summary>
    /// <param name="rows">プロジェクト表の行。番号が空欄の行は対応表に含めません。</param>
    /// <returns>プロジェクト表の番号から、その行の名前で作成した <see cref="Project"/> への対応表。</returns>
    static Dictionary<string, Project> CreateProjectsByNumber(IEnumerable<ProjectRow> rows) =>
        rows
            .Where(row => row.Number != "")
            .ToDictionary(row => row.Number, row => new Project(row.Name));

    /// <summary>
    /// Excel の日時値を日本時間として解釈します。
    /// </summary>
    /// <param name="value">Excel に記録されている日本時間の日時値。</param>
    /// <returns>日本時間の時差を持つ日時。</returns>
    static DateTimeOffset ToJapanTime(DateTime value) => new(value, JapanTime.Offset);
}
