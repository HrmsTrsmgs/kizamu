using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>開始・終了時刻の表示とHTML属性、記録中の経過時間の更新・停止を検証します。</summary>
public sealed class TimeRecordTimesViewTests : IDisposable
{
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>記録の終了結果や経過時間の期待値に使う固定の時刻です。</summary>
    static readonly DateTimeOffset 終了時刻 = 開始時刻.AddMinutes(90);
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>時間の経過を手動で進め、実時間を待たずに更新のタイミングを検証する時計です。</summary>
    readonly FakeTimeProvider clock = new(開始時刻);

    /// <summary>終了時刻を指定し、経過時間が現在時刻に左右されない表示を用意します。</summary>
    IRenderedComponent<TimeRecordTimesView> 終了済みの表示 => field ??= 表示する(開始時刻, 終了時刻);
    /// <summary>終了時刻を指定せず、時計を進めて経過時間を更新できる表示を用意します。</summary>
    IRenderedComponent<TimeRecordTimesView> 記録中の表示 => field ??= 表示する(開始時刻, null);

    /// <summary>表示用の時計を差し替え、経過時間の更新をテストから進められるようにします。</summary>
    public TimeRecordTimesViewTests() => context.Services.AddSingleton<TimeProvider>(clock);

    /// <summary>記録時刻の表示を初期化する前に破棄できます。</summary>
    [Fact]
    public void 記録時刻の表示を初期化する前に破棄できます()
    {
        var tested = ActivatorUtilities.CreateInstance<TimeRecordTimesView>(context.Services);

        var 破棄 = tested.Dispose;

        破棄.Should().NotThrow();
    }

    /// <summary>整形した開始時刻と終了時刻をそれぞれの時刻欄に表示します。</summary>
    [Fact]
    public void 整形した開始時刻と終了時刻をそれぞれの時刻欄に表示します()
    {
        var 表示時刻 =
            from time in 終了済みの表示.FindAll("time")
            select time.TextContent;
        表示時刻.Should().Equal(
            TimeRecordTimesFormatter.FormatDateTime(開始時刻), TimeRecordTimesFormatter.FormatDateTime(終了時刻));
    }

    /// <summary>開始時刻と終了時刻のdatetime属性はHTMLで有効な日時形式です。</summary>
    [Fact]
    public void 開始時刻と終了時刻のdatetime属性はHTMLで有効な日時形式です()
    {
        var 時刻要素 = 終了済みの表示.FindAll("time");

        時刻要素.Should().HaveCount(2);
        var 日時属性 =
            from time in 時刻要素
            select time.GetAttribute("datetime");
        日時属性.Should().AllSatisfy(
            it => it.Should().MatchRegex(@"^\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}(?::\d{2}(?:\.\d{1,3})?)?(?:Z|[+-]\d{2}:\d{2})$"));
    }

    /// <summary>開始と終了のdatetime属性は元の時刻を示します。</summary>
    [Fact]
    public void 開始と終了のdatetime属性は元の時刻を示します()
    {
        var 時刻要素 = 終了済みの表示.FindAll("time");

        DateTimeOffset.TryParse(時刻要素[0].GetAttribute("datetime"), out var 開始日時).Should().BeTrue();
        DateTimeOffset.TryParse(時刻要素[1].GetAttribute("datetime"), out var 終了日時).Should().BeTrue();
        開始日時.Should().Be(開始時刻);
        終了日時.Should().Be(終了時刻);
    }

    /// <summary>開始時刻と終了時刻のdatetime属性は小数秒の4桁目以降を切り捨てます。</summary>
    [Fact]
    public void 開始時刻と終了時刻のdatetime属性は小数秒の4桁目以降を切り捨てます()
    {
        var 開始時刻 = DateTimeOffset.Parse("2026-08-01T23:59:59.9999999+09:00");
        var 終了時刻 = DateTimeOffset.Parse("2026-08-02T00:00:59.9999999+09:00");
        var tested = 表示する(開始時刻, 終了時刻);

        var 日時属性 =
            from time in tested.FindAll("time")
            select time.GetAttribute("datetime");
        日時属性.Should().Equal(
            "2026-08-01T23:59:59.999+09:00", "2026-08-02T00:00:59.999+09:00");
    }

    /// <summary>記録中の作業時間は次の分に達すると表示が一分進みます。</summary>
    [Fact]
    public async Task 記録中の作業時間は次の分に達すると表示が一分進みます()
    {
        clock.SetUtcNow(開始時刻.AddMinutes(90).AddSeconds(59));

        var tested = 記録中の表示;
        tested.Find(".time-record-duration-value").TextContent.Should().Be(
            TimeRecordTimesFormatter.FormatDuration(終了時刻 - 開始時刻));

        await tested.InvokeAsync(() => clock.Advance(TimeSpan.FromSeconds(1)));

        tested.Find(".time-record-duration-value").TextContent.Should().Be(
            TimeRecordTimesFormatter.FormatDuration(終了時刻 - 開始時刻 + TimeSpan.FromMinutes(1)));
    }

    /// <summary>終了済みの記録は現在時刻を取得せずに作業時間を表示します。</summary>
    [Fact]
    public void 終了済みの記録は現在時刻を取得せずに作業時間を表示します()
    {
        clock.AutoAdvanceAmount = TimeSpan.FromSeconds(1);

        終了済みの表示.Find(".time-record-duration-value").TextContent.Should().Be(
            TimeRecordTimesFormatter.FormatDuration(終了時刻 - 開始時刻));

        clock.AutoAdvanceAmount = TimeSpan.Zero;
        clock.GetUtcNow().Should().Be(clock.Start);
    }

    /// <summary>記録を終了すると定期的な再描画を停止します。</summary>
    [Fact]
    public async Task 記録を終了すると定期的な再描画を停止します()
    {
        var tested = 記録中の表示;
        tested.Render(it => it.Add(it => it.Record, tested.Instance.Record.End(終了時刻)));
        var 終了後の描画回数 = tested.RenderCount;

        await tested.InvokeAsync(() => clock.Advance(TimeSpan.FromSeconds(1)));

        tested.RenderCount.Should().Be(終了後の描画回数);
    }

    /// <summary>記録中の場合は終了時刻の代わりに記録中と表示します。</summary>
    [Fact]
    public void 記録中の場合は終了時刻の代わりに記録中と表示します()
    {
        記録中の表示.Find(".recording-label").TextContent.Should().Be("記録中");
        記録中の表示.FindAll("time").Should().ContainSingle();
    }

    /// <summary>操作欄にだけ時刻のアクセシブルな名前を付けます。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 操作欄にだけ時刻のアクセシブルな名前を付けます(bool 操作欄)
    {
        var tested =
            context.Render<TimeRecordTimesView>(
                it => it
                    .Add(it => it.Record, new TimeRecord(Guid.Empty, 開始時刻, 終了時刻))
                    .Add(it => it.Labelled, 操作欄));

        var 時刻のアクセシブルな名前 =
            from time in tested.FindAll("time")
            select time.GetAttribute("aria-label");
        時刻のアクセシブルな名前.Should().Equal(
            操作欄 ? "開始時刻" : null, 操作欄 ? "終了時刻" : null);
    }

    /// <summary>指定した開始・終了時刻を持つ作業記録を使い、時刻表示を描画します。</summary>
    IRenderedComponent<TimeRecordTimesView> 表示する(DateTimeOffset 開始時刻, DateTimeOffset? 終了時刻) =>
        context.Render<TimeRecordTimesView>(
            it => it.Add(it => it.Record, new TimeRecord(Guid.Empty, 開始時刻, 終了時刻)));

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
