using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

/// <summary>記録の時刻を日本時間で、経過時間を通算の時間と分で、並行数の逆数を四捨五入した整数の百分率で表示する書式を検証します。</summary>
public sealed class TimeRecordTimesFormatterTests
{
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>作業時間の開始時刻を共通にして、終了状態だけを変えて比較できる記録です。</summary>
    readonly TimeRecord 記録中 = TimeRecord.Start(開始時刻);

    /// <summary>作業時間表示で参照する、テストから進められる時計です。</summary>
    readonly FakeTimeProvider clock = new(開始時刻);
    /// <summary>通常の作業が一時間半で終了した状態です。</summary>
    readonly TimeRecord 終了済みの記録;

    /// <summary>記録中の作業と同じ開始時刻を持つ終了済みの記録を用意します。</summary>
    public TimeRecordTimesFormatterTests() => 終了済みの記録 = 記録中.End(開始時刻.AddMinutes(90));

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

    /// <summary>記録中の作業時間は時計の現在時刻に従い、次の分に達すると一分進みます。</summary>
    [Fact]
    public void 記録中の作業時間は時計の現在時刻が次の分に達すると一分進みます()
    {
        clock.SetUtcNow(開始時刻.AddMinutes(90).AddSeconds(59));

        TimeRecordTimesFormatter.FormatDuration(記録中, clock).Should().Be("1時間30分");

        clock.Advance(TimeSpan.FromSeconds(1));

        TimeRecordTimesFormatter.FormatDuration(記録中, clock).Should().Be("1時間31分");
    }

    /// <summary>終了済みの作業時間は終了時刻を使い、現在時刻を読み取りません。</summary>
    [Fact]
    public void 終了済みの記録は現在時刻を取得せずに作業時間を表示します()
    {
        clock.AutoAdvanceAmount = TimeSpan.FromSeconds(1);

        TimeRecordTimesFormatter.FormatDuration(終了済みの記録, clock).Should().Be("1時間30分");

        clock.AutoAdvanceAmount = TimeSpan.Zero;
        clock.GetUtcNow().Should().Be(clock.Start);
    }

    /// <summary>並行数の逆数を百分率に直し、四捨五入した整数の割合として表示します。</summary>
    [Theory]
    [InlineData(1, "100%", Skip = "実質時間 13-1: 単独（並行数1）の割合を「100%」にする整形の契約です。公開APIの名前と形は未確定のため仮宣言のメソッドで確認します。割合の表示を扱うときに解除する")]
    [InlineData(2, "50%", Skip = "実質時間 13-2: 並行数2の逆数を百分率にした「50%」にする整形の契約です。公開APIの名前と形は未確定のため仮宣言のメソッドで確認します。割合の表示を扱うときに解除する")]
    [InlineData(3, "33%", Skip = "実質時間 13-3: 割り切れない100/3=33.33を整数の「33%」にする整形の契約です。公開APIの名前と形は未確定のため仮宣言のメソッドで確認します。割合の表示を扱うときに解除する")]
    [InlineData(6, "17%", Skip = "実質時間 13-4: 100/6=16.67を四捨五入して「17%」にする（切り捨てと区別する）整形の契約です。公開APIの名前と形は未確定のため仮宣言のメソッドで確認します。割合の表示を扱うときに解除する")]
    [InlineData(8, "13%", Skip = "実質時間 13-5: 100/8=12.5を四捨五入して「13%」にする（偶数丸めと区別する）整形の契約です。公開APIの名前と形は未確定のため仮宣言のメソッドで確認します。割合の表示を扱うときに解除する")]
    public void 並行数の逆数を四捨五入した整数の百分率で表示します(int 並行数, string 表示)
    {
        TimeRecordTimesFormatter.FormatApportionedPercentage(並行数).Should().Be(表示);
    }
}
