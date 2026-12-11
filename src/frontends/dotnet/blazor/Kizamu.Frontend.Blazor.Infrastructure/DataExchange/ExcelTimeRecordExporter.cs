using System.Globalization;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Riok.Mapperly.Abstractions;
using ProjectRow = Kizamu.DataExchange.Templates.Spreadsheets.Projects;
using TimeRecordRow = Kizamu.DataExchange.Templates.Spreadsheets.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// 利用者の作業記録と登録プロジェクトを、指定された Excel ひな型を使って出力します。
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ExcelTimeRecordExporter
{
    /// <summary>
    /// 本人の作業記録と登録プロジェクトを、指定された Excel ひな型に書き込みます。
    /// </summary>
    /// <param name="records">出力する本人の作業記録。</param>
    /// <param name="registeredProjects">作業記録に使われていないものも含む、本人の登録プロジェクト。</param>
    /// <param name="template">利用者が指定した、Kizamu の項目を持つ Excel ひな型。読み込み位置が先頭にあるストリームを渡します。</param>
    /// <param name="destination">完成したブックの保存先ストリーム。</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="template"/> がシーク可能で、読み込み位置が先頭にない場合。
    /// </exception>
    public static void Export(
        IEnumerable<TimeRecord> records,
        IEnumerable<Project> registeredProjects,
        Stream template,
        Stream destination)
    {
        if (template.CanSeek && template.Position != 0)
        {
            throw new ArgumentException("ひな型は読み込み位置を先頭にして指定してください。", nameof(template));
        }

        TimeRecord[] timeRecords = [.. records];
        IEnumerable<Project> recordProjects =
            from record in timeRecords
            where record.Project is not null
            select record.Project;
        Project[] projects = [.. registeredProjects.Concat(recordProjects).Distinct()];

        using var workingTemplate = new MemoryStream();
        var preparedTemplate =
            ExcelTemplateRows.Prepare(
                template, (timeRecords.Length, projects.Length), workingTemplate);

        using var workbook = KizamuDataBook.Open(preparedTemplate, allowMissingTargets: true);
        workbook.Replace(ToExportData(timeRecords, projects));
        workbook.SaveAs(destination);
    }

    /// <summary>
    /// 作業記録と登録プロジェクトを、Excel ブックに書き込むデータへ変換します。プロジェクトには出力のたびにファイル内だけで通し番号を振り、作業記録の所属先はその番号で示します。
    /// </summary>
    /// <param name="timeRecords">作業記録表に書き込む本人の作業記録。</param>
    /// <param name="projects">プロジェクト表に書き込む登録プロジェクトと、作業記録の所属先。</param>
    /// <returns>作業記録表とプロジェクト表に書き込む行をまとめたデータ。</returns>
    static KizamuDataData ToExportData(TimeRecord[] timeRecords, Project[] projects)
    {
        var numbersByProject =
            projects
                .Index()
                .ToDictionary(
                    it => it.Item,
                    it => (it.Index + 1).ToString(CultureInfo.InvariantCulture));

        return new()
        {
            TimeRecords =
                [
                    .. from record in timeRecords
                       select ToTimeRecordRow(
                           record,
                           record.Project is { } project ? numbersByProject[project] : "")
                ],
            Projects =
                [
                    .. from project in projects
                       select ToProjectRow(project, numbersByProject[project])
                ],
        };
    }

    /// <summary>
    /// 作業記録を、所属先のファイル内の番号とともに作業記録表の行に変換します。
    /// </summary>
    /// <param name="record">行に変換する作業記録。</param>
    /// <param name="projectNumber">所属先のファイル内の番号。所属がない場合は空文字列。</param>
    /// <returns>開始日時、終了日時、所属先の番号と名前を入れた作業記録表の行。</returns>
    private static partial TimeRecordRow ToTimeRecordRow(TimeRecord record, string projectNumber);

    /// <summary>
    /// プロジェクトを、ファイル内の番号とともにプロジェクト表の行に変換します。
    /// </summary>
    /// <param name="project">行に変換するプロジェクト。</param>
    /// <param name="number">プロジェクトのファイル内の番号。</param>
    /// <returns>番号と名前を入れたプロジェクト表の行。</returns>
    private static partial ProjectRow ToProjectRow(Project project, string number);

    /// <summary>
    /// 日時を日本時間に換算し、オフセットを取り除いて Excel の日時値に変換します。
    /// </summary>
    /// <param name="timestamp">日本時間に換算するオフセット付きの日時。</param>
    /// <returns>Excel に書き込む、オフセットを含まない日本時間の日時。</returns>
    [UserMapping(Default = true)]
    static DateTime ToExcelDateTime(DateTimeOffset timestamp) => timestamp.ToOffset(JapanTime.Offset).DateTime;
}
