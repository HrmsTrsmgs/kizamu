using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

/// <summary>記録の時刻を日本時間で、経過時間を通算の時間と分で表示する書式を検証します。</summary>
public sealed class TimeRecordTimesFormatterTests
{
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");

    /// <summary>開始時刻と終了時刻を日本時間の年月日時分で表示します。</summary>
    [Fact]
    public void 開始時刻と終了時刻を日本時間の年月日時分で表示します()
    {
        TimeRecordTimesFormatter.FormatDateTime(開始時刻).Should().Be("2026/08/01 18:00");
        TimeRecordTimesFormatter.FormatDateTime(開始時刻.AddMinutes(90)).Should().Be("2026/08/01 19:30");
    }

    /// <summary>作業時間を通算の時間と分で表示します。</summary>
    [Theory]
    [InlineData(90, "1時間30分")]
    [InlineData(135, "2時間15分")]
    [InlineData(1575, "26時間15分")]
    public void 作業時間を通算の時間と分で表示します(int 経過分, string 表示)
    {
        TimeRecordTimesFormatter.FormatDuration(TimeSpan.FromMinutes(経過分)).Should().Be(表示);
    }
}
