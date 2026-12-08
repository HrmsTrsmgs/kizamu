using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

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
    /// 記入済みの標準 Excel ブックを開きます。
    /// </summary>
    static FileStream ArrangeSample()
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "KizamuDataSample.xlsx"));
}
