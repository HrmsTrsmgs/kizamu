using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Marimo.SpreadsheetAsData;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// Excel からの作業記録の読み取りを検証します。
/// </summary>
public sealed class ExcelTimeRecordImporterTests
{
    /// <summary>
    /// Excel の開始日時を日本時間として読み取ることを確認します。
    /// </summary>
    [Fact]
    public void Excelの開始日時を日本時間として読み取ります()
    {
        using var 記入例 = ArrangeSample();

        var 記録 = ExcelTimeRecordImporter.Import(記入例).First();

        記録.StartedAt.DateTime.Should().Be(new DateTime(2026, 11, 30, 9, 15, 20));
        記録.StartedAt.Offset.Should().Be(TimeSpan.FromHours(9));
    }

    /// <summary>
    /// Excel の終了日時を日本時間として読み取ることを確認します。
    /// </summary>
    [Fact]
    public void Excelの終了日時を日本時間として読み取ります()
    {
        using var 記入例 = ArrangeSample();

        var 記録 = ExcelTimeRecordImporter.Import(記入例).First();

        記録.EndedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)));
        記録.EndedAt.Value.Offset.Should().Be(TimeSpan.FromHours(9));
    }

    /// <summary>
    /// 終了日時が空欄の記録を日本時間の開始日時と終了日時なしで読み取ることを確認します。
    /// </summary>
    [Fact]
    public void 終了日時が空欄の記録を読み取ります()
    {
        using var 記入例 = ArrangeSample();

        var 記録 = ExcelTimeRecordImporter.Import(記入例).Skip(1).First();

        記録.StartedAt.DateTime.Should().Be(new DateTime(2026, 11, 30, 13, 0, 0));
        記録.StartedAt.Offset.Should().Be(TimeSpan.FromHours(9));
        記録.EndedAt.Should().BeNull();
    }

    /// <summary>
    /// 空の標準 Excel ひな型からは作業記録が生成されないことを確認します。
    /// </summary>
    [Fact]
    public void 空の標準Excelひな型を取り込むと作業記録は0件です()
    {
        using var 標準ひな型 = ArrangeFor空の標準Excelひな型を取り込むと作業記録は0件です();

        ExcelTimeRecordImporter.Import(標準ひな型).Should().BeEmpty();
    }

    /// <summary>
    /// 製品が配布する標準 Excel ひな型を読み取り用に開きます。
    /// </summary>
    static FileStream ArrangeFor空の標準Excelひな型を取り込むと作業記録は0件です()
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));

    /// <summary>
    /// 開始日時が空欄で終了日時が入力された行は作業記録として取り込まないことを確認します。
    /// </summary>
    [Fact]
    public void 開始日時が空欄で終了日時が入力された行は取り込みません()
    {
        using var ひな型 = ArrangeFor開始日時が空欄で終了日時が入力された行は取り込みません();

        ExcelTimeRecordImporter.Import(ひな型).Should().BeEmpty();
    }

    /// <summary>
    /// 標準ひな型の開始日時を空欄のまま終了日時を入力します。
    /// </summary>
    static MemoryStream ArrangeFor開始日時が空欄で終了日時が入力された行は取り込みません()
    {
        using var 元ひな型 = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));
        using var ブック = Workbook.Open(元ひな型);
        ブック.Tables["TimeRecords"].Rows.Single()["終了日時"].Value = new DateTime(2026, 11, 30, 10, 45, 31);
        var ひな型 = new MemoryStream();
        ブック.SaveAs(ひな型);
        ひな型.Position = 0;
        return ひな型;
    }

    /// <summary>
    /// 記入済みの標準 Excel ブックを開きます。
    /// </summary>
    static FileStream ArrangeSample()
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "KizamuDataSample.xlsx"));
}
