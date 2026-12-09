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
    /// SpreadsheetAsData の表名の規則に従って作業記録に対応する表を探します。
    /// </summary>
    /// <param name="template">作業記録の出力に使うひな型の入力ストリーム。</param>
    /// <returns>表の実際の名前と書き込める明細行数。対応する表がなければ <see langword="null"/>。</returns>
    public static (string TableName, int WritableRows)? GetTimeRecordsCapacity(Stream template)
    {
        using var workbook = KizamuDataBook.Open(template, allowMissingTargets: true);
        var table =
            workbook.Tables.SingleOrDefault(
                it => it.Name.ToCSharpIdentifier() == nameof(KizamuDataBook.TimeRecords));
        return table is null ? null : (table.Name, table.Rows.Count());
    }

    /// <summary>
    /// プロジェクト表の実際の名前と書き込める明細行数を取得します。
    /// </summary>
    /// <param name="template">Excel ひな型の入力ストリーム。</param>
    /// <returns>表の名前と書き込める行数。表がなければ <see langword="null"/>。</returns>
    public static (string TableName, int WritableRows)? GetProjectsCapacity(Stream template)
    {
        using var workbook = KizamuDataBook.Open(template, allowMissingTargets: true);
        var table = workbook.Tables.SingleOrDefault(
            it => it.Name.ToCSharpIdentifier() == nameof(KizamuDataBook.Projects));
        return table is null ? null : (table.Name, table.Rows.Count());
    }

    /// <summary>
    /// 表の末尾に明細行を追加し、加工済みひな型を保存します。
    /// </summary>
    /// <param name="input">入力ストリームとひな型の開始位置。</param>
    /// <param name="tableName">明細を追加する表の名前。</param>
    /// <param name="rowsToAdd">明細の追加件数。</param>
    /// <param name="destination">加工済みひな型の保存先。</param>
    public static void AddRows(
        (Stream Stream, long Position) input,
        string tableName,
        int rowsToAdd,
        MemoryStream destination)
    {
        input.Stream.Position = input.Position;
        using var workbook = new XLWorkbook(input.Stream);
        workbook.Table(tableName, StringComparison.Ordinal).DataRange.LastRow().InsertRowsBelow(rowsToAdd);
        workbook.SaveAs(destination);
    }
}
