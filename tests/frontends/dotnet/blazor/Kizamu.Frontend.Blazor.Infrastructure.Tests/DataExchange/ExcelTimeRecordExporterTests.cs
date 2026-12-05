using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Marimo.SpreadsheetAsData;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// 利用者が選んだ Excel ひな型への作業記録の出力を検証します。
/// </summary>
public sealed class ExcelTimeRecordExporterTests
{
    /// <summary>
    /// 指定したひな型のタイトルが残り、同じブックに本人の記録が書き込まれることを確認します。
    /// </summary>
    [Fact]
    public void 利用者が指定したExcelひな型に本人の作業記録を出力すると指定した帳票タイトルと記録の開始日時が入ります()
    {
        using var 指定したひな型 = OpenTemplate("CustomTimeRecordTemplate.xlsx");
        var 開始日時 = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        using var 出力 = new MemoryStream();

        ExcelTimeRecordExporter.Export(
            [TimeRecord.Start(開始日時).End(開始日時.AddHours(1))],
            template: 指定したひな型,
            destination: 出力);

        出力.Position = 0;
        using var ブック = Workbook.Open(出力);
        var 作業記録シート = ブック.Sheets["作業記録"];
        object 帳票タイトル = 作業記録シート.Cells["B2"].Value;
        object 記録の開始日時 = 作業記録シート.Cells["B5"].Value;
        帳票タイトル.Should().Be("開発チームの作業日報");
        記録の開始日時.Should().Be(開始日時.DateTime);
    }

    /// <summary>
    /// テスト用に保存した利用者の Excel ひな型を開きます。
    /// </summary>
    static FileStream OpenTemplate(string fileName) =>
        File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", fileName));
}
