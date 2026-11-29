using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

public sealed class TimeRecordDurationRefreshTimerTests : IDisposable
{
    readonly FakeTimeProvider clock = new();
    readonly TimeRecordDurationRefreshTimer tested;
    int 更新回数;

    public TimeRecordDurationRefreshTimerTests()
    {
        tested = new(clock, () => 更新回数++);
        tested.ScheduleRefresh(true);
    }

    [Fact]
    public void 記録中に更新タイマーを設定し直すと一秒後から一秒に一度だけ更新を通知します()
    {
        clock.Advance(TimeSpan.FromMilliseconds(500));

        tested.ScheduleRefresh(true);

        clock.Advance(TimeSpan.FromMilliseconds(500));
        更新回数.Should().Be(0);
        clock.Advance(TimeSpan.FromMilliseconds(500));
        更新回数.Should().Be(1);
        clock.Advance(TimeSpan.FromSeconds(1));
        更新回数.Should().Be(2);
    }

    [Fact]
    public void 記録が終了済みになると更新タイマーの定期通知が止まります()
    {
        tested.ScheduleRefresh(false);
        clock.Advance(TimeSpan.FromSeconds(1));

        更新回数.Should().Be(0);
    }

    [Fact]
    public void 記録中に更新タイマーを破棄すると定期通知が止まります()
    {
        tested.Dispose();
        clock.Advance(TimeSpan.FromSeconds(1));

        更新回数.Should().Be(0);
    }

    public void Dispose() => tested.Dispose();
}
