using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Marimo.SpreadsheetAsData;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// 利用者が選んだ Excel ひな型への作業記録の出力を検証します。
/// </summary>
public sealed class ExcelTimeRecordExporterTests : IDisposable
{
    /// <summary>ひな型に書き込む作業記録の開始日時です。</summary>
    readonly DateTimeOffset 開始日時 = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    /// <summary>ひな型に書き込む作業記録の終了日時です。</summary>
    readonly DateTimeOffset 終了日時;

    /// <summary>ひな型に書き込む終了済みの作業記録です。</summary>
    readonly TimeRecord 作業記録;

    /// <summary>利用者が指定した Excel ひな型を読み取るためのストリームです。</summary>
    readonly FileStream 指定したひな型;

    /// <summary>ひな型を使った出力を読み戻すためのストリームです。</summary>
    readonly MemoryStream 出力;

    /// <summary>
    /// 各テストに利用者が指定したひな型と終了済みの作業記録を用意します。
    /// </summary>
    public ExcelTimeRecordExporterTests()
    {
        終了日時 = 開始日時.AddHours(1);
        作業記録 = TimeRecord.Start(開始日時).End(終了日時);
        指定したひな型 =
            File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "CustomTimeRecordTemplate.xlsx"));
        出力 = new();
    }

    /// <summary>
    /// 指定したひな型のタイトルが残り、同じブックに本人の記録が書き込まれることを確認します。
    /// </summary>
    [Fact]
    public void 利用者が指定したExcelひな型に本人の作業記録を出力すると指定した帳票タイトルと記録の開始日時が入ります()
    {
        ExcelTimeRecordExporter.Export([作業記録], template: 指定したひな型, destination: 出力);

        using var ブック = OpenExportedWorkbook();
        var 作業記録シート = ブック.Sheets["作業記録"];
        (作業記録シート.Cells["B2"].Value as object).Should().Be("開発チームの作業日報");
        (作業記録シート.Cells["B5"].Value as object).Should().Be(開始日時.DateTime);
    }

    /// <summary>
    /// 終了済みの作業記録の終了日時が Excel の日時値として読み戻せることを確認します。
    /// </summary>
    [Fact]
    public void 指定したExcelひな型に終了済みの作業記録を出力すると終了日時がExcel日時として入ります()
    {
        ExcelTimeRecordExporter.Export([作業記録], template: 指定したひな型, destination: 出力);

        using var ブック = OpenExportedWorkbook();
        var 作業記録シート = ブック.Sheets["作業記録"];
        (作業記録シート.Cells["C5"].Value as object).Should().Be(終了日時.DateTime);
    }

    /// <summary>
    /// テストで使用したひな型と出力のストリームを閉じます。
    /// </summary>
    public void Dispose()
    {
        出力.Dispose();
        指定したひな型.Dispose();
    }

    /// <summary>
    /// 書き込まれた出力を先頭から Excel ブックとして開きます。
    /// </summary>
    Workbook OpenExportedWorkbook()
    {
        出力.Position = 0;
        return Workbook.Open(出力);
    }
}
