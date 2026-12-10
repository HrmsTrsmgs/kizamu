using ClosedXML.Excel;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Marimo.SpreadsheetAsData;

namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// Excel ひな型の明細行数を確認し、書式を保って行を増やします。
/// </summary>
static class ExcelTemplateRows
{
    /// <summary>
    /// 作業記録表とプロジェクト表を順に整え、出力に使うひな型を返します。
    /// </summary>
    /// <param name="template">読み込み位置が先頭にあるひな型。</param>
    /// <param name="rowCounts">書き込む作業記録と登録プロジェクトの件数。</param>
    /// <param name="workingTemplate">入力のコピーや加工済みひな型を保存する空のストリーム。</param>
    /// <returns>読み込み位置を整えたひな型。</returns>
    public static Stream Prepare(Stream template, (int TimeRecords, int Projects) rowCounts, MemoryStream workingTemplate)
    {
        if (!template.CanSeek)
        {
            template.CopyTo(workingTemplate);
            workingTemplate.Position = 0;
            template = workingTemplate;
        }

        template = PrepareTable(template, nameof(KizamuDataBook.TimeRecords), rowCounts.TimeRecords, workingTemplate);
        return PrepareTable(template, nameof(KizamuDataBook.Projects), rowCounts.Projects, workingTemplate);
    }

    /// <summary>
    /// 指定された表の不足行を追加し、次の読み込み位置にそろえます。
    /// </summary>
    /// <param name="template">読み込み位置が先頭にあるひな型。</param>
    /// <param name="targetPropertyName">対応する表を識別する生成プロパティ名。</param>
    /// <param name="requiredRows">書き込みに必要な行数。</param>
    /// <param name="workingTemplate">
    /// 不足行を追加したひな型の保存先。空のストリーム、または <paramref name="template"/> 自身を渡します。
    /// </param>
    /// <returns>読み込み位置を整えたひな型。</returns>
    static Stream PrepareTable(
        Stream template,
        string targetPropertyName,
        int requiredRows,
        MemoryStream workingTemplate)
    {
        if (GetCapacity(template, targetPropertyName) is not { } capacity || requiredRows <= capacity.WritableRows)
        {
            return template;
        }

        using (var workbook = new XLWorkbook(template))
        {
            workbook.Table(capacity.TableName, StringComparison.Ordinal)
                .DataRange.LastRow().InsertRowsBelow(requiredRows - capacity.WritableRows);
            workbook.SaveAs(workingTemplate);
        }

        workingTemplate.Position = 0;
        return workingTemplate;
    }

    /// <summary>
    /// 対応する表の名前と書き込める行数を取得し、読み込み位置を先頭に戻します。
    /// </summary>
    /// <param name="template">読み込み位置が先頭にある、シーク可能なひな型。</param>
    /// <param name="targetPropertyName">対応する表を識別する生成プロパティ名。</param>
    /// <returns>ひな型に記録された表名と書き込める明細行数。対応する表がなければ <see langword="null"/>。</returns>
    static (string TableName, int WritableRows)? GetCapacity(Stream template, string targetPropertyName)
    {
        (string TableName, int WritableRows)? capacity;
        using (var workbook = KizamuDataBook.Open(template, allowMissingTargets: true))
        {
            var table = workbook.Tables.SingleOrDefault(it => it.Name.ToCSharpIdentifier() == targetPropertyName);
            capacity = table is null ? null : (table.Name, table.Rows.Count());
        }

        template.Position = 0;
        return capacity;
    }
}
