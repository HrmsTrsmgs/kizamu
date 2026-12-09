using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

/// <summary>記録中だけ一秒周期で通知し、再設定や破棄で以前の通知を止めることを検証します。</summary>
public sealed class TimeRecordDurationRefreshTimerTests : IDisposable
{
    /// <summary>時間の経過を手動で進め、実時間を待たずに更新のタイミングを検証する時計です。</summary>
    readonly FakeTimeProvider clock = new();
    /// <summary>時計を手動で進めて通知回数と停止タイミングを確認するタイマーです。</summary>
    readonly TimeRecordDurationRefreshTimer tested;
    /// <summary>時計を進めたときに発生した更新通知の回数です。</summary>
    int 更新回数;

    /// <summary>記録中の更新通知が有効で、テストから経過時間と通知回数を観測できる状態を用意します。</summary>
    public TimeRecordDurationRefreshTimerTests()
    {
        tested = new(clock, () => 更新回数++);
        tested.ScheduleRefresh(true);
    }

    /// <summary>記録中に更新タイマーを設定し直すと一秒後から一秒に一度だけ更新を通知します。</summary>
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

    /// <summary>記録が終了済みになると更新タイマーの定期通知が止まります。</summary>
    [Fact]
    public void 記録が終了済みになると更新タイマーの定期通知が止まります()
    {
        tested.ScheduleRefresh(false);
        clock.Advance(TimeSpan.FromSeconds(1));

        更新回数.Should().Be(0);
    }

    /// <summary>記録中に更新タイマーを破棄すると定期通知が止まります。</summary>
    [Fact]
    public void 記録中に更新タイマーを破棄すると定期通知が止まります()
    {
        tested.Dispose();
        clock.Advance(TimeSpan.FromSeconds(1));

        更新回数.Should().Be(0);
    }

    /// <summary>ケース終了後の定期通知が残らないようにタイマーを解放します。</summary>
    public void Dispose() => tested.Dispose();
}
