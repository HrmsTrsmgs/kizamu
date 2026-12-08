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
    /// <param name="workbook">作業記録の出力に使うひな型のブック。</param>
    /// <returns>表の実際の名前と書き込める明細行数。対応する表がなければ <see langword="null"/>。</returns>
    public static (string TableName, int WritableRows)? GetTimeRecordsCapacity(KizamuDataBook workbook)
    {
        var table =
            workbook.Tables.SingleOrDefault(
                it => it.Name.ToCSharpIdentifier() == nameof(KizamuDataBook.TimeRecords));
        return table is null ? null : (table.Name, table.Rows.Count());
    }

    /// <summary>
    /// 明細行が足りない場合は、ひな型に行を追加して開き直します。
    /// </summary>
    /// <param name="workbook">明細行数を確認した元のブック。</param>
    /// <param name="input">ひな型の入力ストリームと、最初に開いた位置。</param>
    /// <param name="capacity">作業記録の表の実名と書き込める明細行数。</param>
    /// <param name="recordCount">出力する作業記録の件数。</param>
    /// <param name="workingTemplate">行を追加したひな型の保存に使う作業用ストリーム。</param>
    /// <returns>必要な明細行を持つブック。</returns>
    /// <remarks>開き直す際は元のブックを閉じます。呼び出し元が戻り値のブックを破棄します。</remarks>
    public static KizamuDataBook EnsureCapacity(
        KizamuDataBook workbook,
        (Stream Stream, long Position) input,
        (string TableName, int WritableRows) capacity,
        int recordCount,
        MemoryStream workingTemplate)
    {
        var shortage = recordCount - capacity.WritableRows;
        if (shortage <= 0)
        {
            return workbook;
        }

        workbook.Dispose();
        input.Stream.Position = input.Position;
        Insert(input.Stream, capacity.TableName, shortage, workingTemplate);
        workingTemplate.Position = 0;
        return KizamuDataBook.Open(workingTemplate, allowMissingTargets: true);
    }

    /// <summary>
    /// 表の最後の明細行の下に行を追加し、ひな型を保存します。
    /// </summary>
    static void Insert(Stream template, string tableName, int rowsToAdd, Stream destination)
    {
        using var workbook = new XLWorkbook(template);
        var table = workbook.Table(tableName, StringComparison.Ordinal);
        table.DataRange.LastRow().InsertRowsBelow(rowsToAdd);
        workbook.SaveAs(destination);
    }
}
