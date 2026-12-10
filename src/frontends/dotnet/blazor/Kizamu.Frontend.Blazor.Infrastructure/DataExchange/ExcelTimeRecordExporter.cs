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

        using var workingTemplate = new MemoryStream();
        (TimeRecord[] TimeRecords, Project[] Projects) export = ([.. records], [.. registeredProjects]);
        var preparedTemplate =
            ExcelTemplateRows.Prepare(
                template, (export.TimeRecords.Length, export.Projects.Length), workingTemplate);

        using var workbook = KizamuDataBook.Open(preparedTemplate, allowMissingTargets: true);
        workbook.Replace(ToExportData(export));
        workbook.SaveAs(destination);
    }

    /// <summary>
    /// 作業記録と登録プロジェクトを、Excel ブックに書き込むデータへ変換します。
    /// </summary>
    /// <param name="data">作業記録表とプロジェクト表に書き込む本人の記録と登録プロジェクト。</param>
    /// <returns>作業記録表とプロジェクト表に書き込む行をまとめたデータ。</returns>
    private static partial KizamuDataData ToExportData(
        (IEnumerable<TimeRecord> TimeRecords, IEnumerable<Project> Projects) data);

    /// <summary>
    /// 日時を日本時間に換算し、オフセットを取り除いて Excel の日時値に変換します。
    /// </summary>
    /// <param name="timestamp">日本時間に換算するオフセット付きの日時。</param>
    /// <returns>Excel に書き込む、オフセットを含まない日本時間の日時。</returns>
    [UserMapping(Default = true)]
    static DateTime ToExcelDateTime(DateTimeOffset timestamp) => timestamp.ToOffset(TimeSpan.FromHours(9)).DateTime;
}
