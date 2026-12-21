using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// 利用者の作業記録と登録プロジェクトを、指定された Excel ひな型を使って出力します。
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ExcelTimeRecordExporter
{
    /// <summary>
    /// 本人の作業記録と登録プロジェクトを、指定された Excel ひな型に書き込みます。プロジェクト表には、登録プロジェクトと作業記録の所属先を、同じインスタンスなら1行にして書き込みます。
    /// </summary>
    /// <param name="records">出力する本人の作業記録。</param>
    /// <param name="registeredProjects">作業記録に使われていないものも含む、本人の登録プロジェクト。作業記録の所属先と同じプロジェクトは、同じインスタンスを渡します。</param>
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
        workbook.Replace(ToExportData(NumberProjects(timeRecords, projects)));
        workbook.SaveAs(destination);
    }

    /// <summary>
    /// プロジェクトにファイル内だけで通用する通し番号を振り、作業記録には所属先の番号を付けます。番号は出力のたびに先頭から振り直します。
    /// </summary>
    /// <param name="timeRecords">番号を付ける作業記録。</param>
    /// <param name="projects">番号を振るプロジェクト。同じインスタンスは1回だけ含めます。</param>
    /// <returns>番号を振ったプロジェクトと、所属先の番号を付けた作業記録。</returns>
    static (NumberedTimeRecord[] TimeRecords, NumberedProject[] Projects) NumberProjects(
        TimeRecord[] timeRecords,
        Project[] projects)
    {
        NumberedProject[] numberedProjects =
            [
                .. from item in projects.Index()
                   select new NumberedProject(item.Index + 1, item.Item)
            ];
        var numbersByProject = numberedProjects.ToDictionary(it => it.Project, it => it.Number);

        return (
            [
                .. from record in timeRecords
                   select new NumberedTimeRecord(
                       record,
                       record.Project is { } project
                           ? numbersByProject[project]
                           : null)
            ],
            numberedProjects);
    }

    /// <summary>
    /// 番号を付けた作業記録とプロジェクトを、Excel ブックに書き込むデータへ変換します。
    /// </summary>
    /// <param name="data">作業記録表とプロジェクト表に書き込む、番号を付けた作業記録とプロジェクト。</param>
    /// <returns>作業記録表とプロジェクト表に書き込む行をまとめたデータ。</returns>
    private static partial KizamuDataData ToExportData(
        (IEnumerable<NumberedTimeRecord> TimeRecords, IEnumerable<NumberedProject> Projects) data);

    /// <summary>
    /// 番号を付けた作業記録を、作業記録表の行に変換します。
    /// </summary>
    /// <param name="record">行に変換する、所属先の番号を付けた作業記録。</param>
    /// <returns>開始日時、終了日時、実時間、所属先の番号と名前を入れた作業記録表の行。記録中は終了日時と実時間が空欄です。</returns>
    [MapNestedProperties(nameof(NumberedTimeRecord.Record))]
    [MapProperty($"{nameof(NumberedTimeRecord.Record)}.{nameof(TimeRecord.Project)}.{nameof(Project.Name)}", nameof(TimeRecordRow.ProjectName))]
    private static partial TimeRecordRow ToTimeRecordRow(NumberedTimeRecord record);

    /// <summary>
    /// 番号を振ったプロジェクトを、プロジェクト表の行に変換します。
    /// </summary>
    /// <param name="project">行に変換する、番号を振ったプロジェクト。</param>
    /// <returns>番号、名前とアーカイブ状態を入れたプロジェクト表の行。</returns>
    [MapNestedProperties(nameof(NumberedProject.Project))]
    private static partial ProjectRow ToProjectRow(NumberedProject project);

    /// <summary>
    /// 日時を日本時間に換算し、オフセットを取り除いて Excel の日時値に変換します。
    /// </summary>
    /// <param name="timestamp">日本時間に換算するオフセット付きの日時。</param>
    /// <returns>Excel に書き込む、オフセットを含まない日本時間の日時。</returns>
    [UserMapping(Default = true)]
    static DateTime ToExcelDateTime(DateTimeOffset timestamp) => timestamp.ToOffset(JapanTime.Offset).DateTime;

    /// <summary>
    /// ファイル内の番号を振ったプロジェクトです。
    /// </summary>
    /// <param name="Number">プロジェクトのファイル内の番号。</param>
    /// <param name="Project">番号を振ったプロジェクト。</param>
    private sealed record NumberedProject(int Number, Project Project);

    /// <summary>
    /// 所属先のファイル内の番号を付けた作業記録です。
    /// </summary>
    /// <param name="Record">作業記録。</param>
    /// <param name="ProjectNumber">所属先のファイル内の番号。所属がない場合は <see langword="null"/>。</param>
    private sealed record NumberedTimeRecord(TimeRecord Record, int? ProjectNumber)
    {
        /// <summary>
        /// 終了済み記録の実時間を Excel の期間シリアル値に対応する日時として取得します。実行中の場合は空欄です。
        /// </summary>
        public DateTime? ActualTime => Record.EndedAt is { } endedAt
            ? DateTime.FromOADate(Record.DurationAt(endedAt).TotalDays)
            : null;
    }
}
