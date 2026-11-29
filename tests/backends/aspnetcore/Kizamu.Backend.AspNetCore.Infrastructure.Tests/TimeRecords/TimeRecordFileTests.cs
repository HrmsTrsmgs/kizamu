using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class TimeRecordFileTests
{
    [Theory]
    [InlineData(nameof(TimeRecordFileFormat.Word))]
    [InlineData(nameof(TimeRecordFileFormat.Excel))]
    public void 終了済みの作業記録をファイルに書いて読み込むと開始と終了の時刻を精度とUTCオフセットまで復元できます(string 形式)
    {
        var format = Enum.Parse<TimeRecordFileFormat>(形式);
        var 開始時刻 = new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)).AddTicks(1_234_567);
        var 終了時刻 = new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)).AddTicks(7_654_321);
        using var 出力 = new MemoryStream();

        TimeRecordFile.Write(出力, format, [TimeRecord.Start(開始時刻).End(終了時刻)]);
        using var ファイル = new MemoryStream(出力.ToArray());
        var 読み込んだ記録 = TimeRecordFile.Read(ファイル, format).Should().ContainSingle().Which;

        読み込んだ記録.StartedAt.Should().BeExactly(開始時刻);
        読み込んだ記録.EndedAt.Should().BeExactly(終了時刻);
    }
}
