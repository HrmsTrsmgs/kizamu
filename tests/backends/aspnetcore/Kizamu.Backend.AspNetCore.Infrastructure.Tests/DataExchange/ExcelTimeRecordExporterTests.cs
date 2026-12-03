using System.Globalization;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.DataExchange;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.DataExchange;

public sealed class ExcelTimeRecordExporterTests
{
    [Fact]
    public void 終了済みの作業記録2件をExcelに出力するとテーブルに記録ごとの開始日時と終了日時が入ります()
    {
        var 時差 = TimeSpan.FromHours(9);
        var 午前 = (開始: new DateTimeOffset(2026, 11, 30, 9, 15, 20, 時差), 終了: new DateTimeOffset(2026, 11, 30, 10, 45, 31, 時差));
        var 午後 = (開始: new DateTimeOffset(2026, 11, 30, 13, 0, 0, 時差), 終了: new DateTimeOffset(2026, 11, 30, 14, 30, 0, 時差));
        using var 出力 = new MemoryStream();

        ExcelTimeRecordExporter.Export(
            [
                TimeRecord.Start(午前.開始).End(午前.終了),
                TimeRecord.Start(午後.開始).End(午後.終了),
            ],
            出力);

        出力.Position = 0;
        using var ブック = KizamuDataBook.Open(出力);
        var 明細 = ブック.TimeRecords;
        明細.Should().HaveCount(2);

        var 日時の組 =
            from 行 in 明細
            select (開始: ParseTimestamp(行.StartedAt), 終了: ParseTimestamp(行.EndedAt));
        日時の組.Should().BeEquivalentTo([午前, 午後]);
    }

    [Fact]
    public void 記録中の作業を出力すると開始日時が入り終了日時は空欄です()
    {
        var 開始時刻 = new DateTimeOffset(2026, 11, 30, 13, 0, 0, TimeSpan.FromHours(9));
        var 終了済み = TimeRecord.Start(開始時刻.AddHours(-2)).End(開始時刻.AddHours(-1));
        using var 出力 = new MemoryStream();

        ExcelTimeRecordExporter.Export([終了済み, TimeRecord.Start(開始時刻)], 出力);

        出力.Position = 0;
        using var ブック = KizamuDataBook.Open(出力);
        var 記録中の行 = ブック.TimeRecords.Should().ContainSingle(it => it.EndedAt == "").Which;
        ParseTimestamp(記録中の行.StartedAt).Should().BeExactly(開始時刻);
    }

    static DateTimeOffset ParseTimestamp(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
