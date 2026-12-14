using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Excel ブックの Kizamu 所定の表から、利用者の作業記録と登録プロジェクトを読み込みます。
/// 通常のセルにある見出しや値から作業記録を推測しません。
/// </summary>
public static class ExcelTimeRecordImporter
{
    /// <summary>
    /// Excel ブックから作業記録と登録プロジェクトを読み込みます。
    /// </summary>
    /// <param name="source">取り込む Excel ブック。</param>
    /// <remarks>
    /// 作業記録表とプロジェクト表のうち、取得できない表だけを0件として扱います。
    /// 取得後の行の列挙や変換で発生した例外は呼び出し元へ伝えます。
    /// </remarks>
    /// <returns>読み込んだ作業記録と、作業記録のないものも含む登録プロジェクトの一覧。開始日時が空欄の行は除外し、「プロジェクト番号」列と「プロジェクト」列が空欄の記録はプロジェクト未指定（<see langword="null"/>）にします。プロジェクト表の「アーカイブ済み」列から各プロジェクトのアーカイブ状態を復元します。同じ番号のプロジェクトは同じインスタンスを共有します。</returns>
    /// <exception cref="InvalidDataException">作業記録表の行が指すプロジェクト番号がプロジェクト表にないとき。その番号のプロジェクト名と、その行の「プロジェクト」列の名前が異なるとき。プロジェクト番号が空欄で「プロジェクト」列に名前があるとき。プロジェクト表の番号が重複しているとき。または、番号のあるプロジェクト行のアーカイブ済み欄が空欄のとき。</exception>
    public static (IReadOnlyList<TimeRecord> TimeRecords, IReadOnlyCollection<Project> Projects) Import(Stream source)
    {
        using var workbook = KizamuDataBook.Open(source, allowMissingTargets: true);
        var timeRecordRows = GetRowsOrEmpty(() => workbook.TimeRecords);
        var projectRows = GetRowsOrEmpty(() => workbook.Projects);

        TimeRecordRow[] rows =
            [
                .. from row in timeRecordRows
                   where row.StartedAt is not null
                   select row
            ];
        var projectsByNumber = CreateProjectsByNumber(projectRows);

        IReadOnlyList<TimeRecord> timeRecords =
            [
                .. from row in rows
                   select new TimeRecord(
                       Guid.NewGuid(),
                       ToJapanTime(row.StartedAt.GetValueOrDefault()),
                       row.EndedAt is { } endedAt
                           ? ToJapanTime(endedAt)
                           : null,
                       ToProject(row, projectsByNumber))
            ];
        return (timeRecords, projectsByNumber.Values);
    }

    /// <summary>
    /// 生成されたテーブルプロパティから行を取得し、プロパティ取得時に例外が発生した場合は0件として扱います。
    /// </summary>
    /// <typeparam name="TRow">テーブルの行型。</typeparam>
    /// <param name="getGeneratedRows">生成されたテーブルプロパティを取得する関数。</param>
    /// <returns>テーブルの行。生成プロパティの取得時に例外が発生した場合は空のシーケンス。</returns>
    /// <remarks>
    /// 表がない場合に生成プロパティが送出する例外の型は未規定です（SpreadsheetAsData Issue #49）。
    /// そのため例外型を限定せず、生成プロパティの取得だけを捕捉します。取得後の行列挙や変換で発生した例外は呼び出し元へ伝えます。
    /// </remarks>
    static IEnumerable<TRow> GetRowsOrEmpty<TRow>(Func<IEnumerable<TRow>> getGeneratedRows)
    {
        try
        {
            return getGeneratedRows();
        }
        catch (Exception)
        {
            return [];
        }
    }

    /// <summary>
    /// 作業記録表の1行が所属するプロジェクトを、プロジェクト番号から決めます。
    /// </summary>
    /// <param name="row">所属先を決める作業記録表の行。</param>
    /// <param name="projectsByNumber">プロジェクト表の番号から作成したプロジェクトの対応表。</param>
    /// <returns>行のプロジェクト番号が指すプロジェクト。番号と名前が空欄の場合は <see langword="null"/>。</returns>
    /// <exception cref="InvalidDataException">プロジェクト番号が空欄で「プロジェクト」列に名前があるとき。プロジェクト番号がプロジェクト表にないとき。または、プロジェクト番号が指すプロジェクト名と、行の「プロジェクト」列の名前が異なるとき。</exception>
    static Project? ToProject(TimeRecordRow row, IReadOnlyDictionary<int, Project> projectsByNumber)
    {
        if (row.ProjectNumber is not { } number)
        {
            if (row.ProjectName != "")
            {
                throw new InvalidDataException(
                    $"作業記録表のプロジェクト番号が空欄ですが、プロジェクト「{row.ProjectName}」が記入されています。");
            }

            return null;
        }

        if (!projectsByNumber.TryGetValue(number, out var project))
        {
            throw new InvalidDataException(
                $"作業記録表のプロジェクト番号「{number}」はプロジェクト表にありません。");
        }

        if (project.Name != row.ProjectName)
        {
            throw new InvalidDataException(
                $"作業記録表のプロジェクト番号「{number}」はプロジェクト表では「{project.Name}」ですが、作業記録表では「{row.ProjectName}」になっています。");
        }

        return project;
    }

    /// <summary>
    /// プロジェクト表の番号ごとに <see cref="Project"/> を1つ作成し、番号からそのインスタンスを引ける対応表を返します。
    /// </summary>
    /// <param name="rows">プロジェクト表の行。番号が空欄の行は対応表に含めません。</param>
    /// <returns>プロジェクト表の番号から、その行から名前とアーカイブ状態を復元した <see cref="Project"/> への対応表。</returns>
    /// <exception cref="InvalidDataException">プロジェクト表の番号が重複しているか、番号のある行のアーカイブ済み欄が空欄のとき。</exception>
    static Dictionary<int, Project> CreateProjectsByNumber(IEnumerable<ProjectRow> rows) =>
        (
            from row in rows
            where row.Number is not null
            group row by row.Number.GetValueOrDefault()
        ).ToDictionary(
            rowsOfNumber => rowsOfNumber.Key,
            rowsOfNumber =>
            {
                if (rowsOfNumber.Skip(1).Any())
                {
                    throw new InvalidDataException(
                        $"プロジェクト表の番号「{rowsOfNumber.Key}」が重複しています。");
                }

                var row = rowsOfNumber.First();
                if (row.IsArchived is null)
                {
                    throw new InvalidDataException(
                        $"プロジェクト表の番号「{rowsOfNumber.Key}」のアーカイブ済み欄が空欄です。");
                }

                return new Project(row.Name) { IsArchived = row.IsArchived.Value };
            });

    /// <summary>
    /// Excel の日時値を日本時間として解釈します。
    /// </summary>
    /// <param name="value">Excel に記録されている日本時間の日時値。</param>
    /// <returns>日本時間の時差を持つ日時。</returns>
    static DateTimeOffset ToJapanTime(DateTime value) => new(value, JapanTime.Offset);
}
