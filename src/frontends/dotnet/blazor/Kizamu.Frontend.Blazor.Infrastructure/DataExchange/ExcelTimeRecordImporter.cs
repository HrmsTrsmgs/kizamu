using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;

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
    /// <exception cref="InvalidDataException">作業記録表の行が指すプロジェクト番号のプロジェクト名と、その行の「プロジェクト」列の名前が異なるとき。</exception>
    public static IReadOnlyList<TimeRecord> Import(Stream source)
    {
        using var workbook = KizamuDataBook.Open(source);
        var data = workbook.Read();

        (int LineNumber, TimeRecordRow Row)[] rows =
            [
                .. from indexed in data.TimeRecords.Index()
                   where indexed.Item.StartedAt is not null
                   select (LineNumber: indexed.Index + 1, Row: indexed.Item)
            ];
        var projectsByNumber = CreateProjectsByNumber(data.Projects);
        VerifyProjectNames(rows, projectsByNumber);

        return
            [
                .. from numbered in rows
                   select new TimeRecord(
                       Guid.NewGuid(),
                       ToJapanTime(numbered.Row.StartedAt.GetValueOrDefault()),
                       numbered.Row.EndedAt is { } endedAt
                           ? ToJapanTime(endedAt)
                           : null,
                       numbered.Row.ProjectNumber == ""
                           ? null
                           : projectsByNumber[numbered.Row.ProjectNumber])
            ];
    }

    /// <summary>
    /// 作業記録表の行が指すプロジェクト番号のプロジェクト名と、その行の「プロジェクト」列の名前が一致することを確認します。
    /// </summary>
    /// <param name="rows">取り込む作業記録表の行と、作業記録表のデータ行での1始まりの行番号。</param>
    /// <param name="projectsByNumber">プロジェクト表の番号から作成したプロジェクトの対応表。</param>
    /// <exception cref="InvalidDataException">プロジェクト番号が指すプロジェクト名と、行の「プロジェクト」列の名前が異なるとき。</exception>
    static void VerifyProjectNames(
        IEnumerable<(int LineNumber, TimeRecordRow Row)> rows,
        IReadOnlyDictionary<string, Project> projectsByNumber)
    {
        foreach (var (lineNumber, row) in rows)
        {
            if (row.ProjectNumber == "")
            {
                continue;
            }

            var projectName = projectsByNumber[row.ProjectNumber].Name;
            if (projectName != row.ProjectName)
            {
                throw new InvalidDataException(
                    $"作業記録表の{lineNumber}行目のプロジェクト番号「{row.ProjectNumber}」はプロジェクト表では「{projectName}」ですが、作業記録表では「{row.ProjectName}」になっています。");
            }
        }
    }

    /// <summary>
    /// プロジェクト表の番号ごとに <see cref="Project"/> を1つ作成し、番号からそのインスタンスを引ける対応表を返します。
    /// </summary>
    /// <param name="rows">プロジェクト表の行。番号が空欄の行は対応表に含めません。</param>
    /// <returns>プロジェクト表の番号から、その行の名前で作成した <see cref="Project"/> への対応表。</returns>
    static Dictionary<string, Project> CreateProjectsByNumber(IEnumerable<ProjectRow> rows) =>
        (
            from row in rows
            where row.Number != ""
            select row
        ).ToDictionary(row => row.Number, row => new Project(row.Name));

    /// <summary>
    /// Excel の日時値を日本時間として解釈します。
    /// </summary>
    /// <param name="value">Excel に記録されている日本時間の日時値。</param>
    /// <returns>日本時間の時差を持つ日時。</returns>
    static DateTimeOffset ToJapanTime(DateTime value) => new(value, JapanTime.Offset);
}
