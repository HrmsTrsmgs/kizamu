using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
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

    /// <summary>開始・終了時刻の表示を確認する通常の終了済み記録です。</summary>
    readonly TimeRecord 終了済みの記録 = new(Guid.Empty, 開始時刻, 終了時刻);
    /// <summary>時計を進めて経過時間を確認する記録中の作業です。</summary>
    readonly TimeRecord 進行中の記録 = new(Guid.Empty, 開始時刻, null);

    /// <summary>固定の終了済み記録を表示する画面です。経過時間は現在時刻に依存しません。</summary>
    IRenderedComponent<TimeRecordTimesView> 終了済みの表示 => field ??= Arrange表示(終了済みの記録);
    /// <summary>既定の進行中記録を表示し、テストから時刻を進めると経過時間が更新される画面です。</summary>
    IRenderedComponent<TimeRecordTimesView> 記録中の表示 => field ??= Arrange表示(進行中の記録);
    /// <summary>パラメーターの初期化や描画をする前の表示です。</summary>
    TimeRecordTimesView 未初期化の表示 => field ??= ActivatorUtilities.CreateInstance<TimeRecordTimesView>(context.Services);

    /// <summary>経過時間表示に使う現在時刻をテストから制御できる前提を用意します。</summary>
    public TimeRecordTimesViewTests() => context.Services.AddSingleton<TimeProvider>(clock);

    /// <summary>記録時刻の表示を初期化する前に破棄できます。</summary>
    [Fact]
    public void 記録時刻の表示を初期化する前に破棄できます()
    {
        var 破棄 = 未初期化の表示.Dispose;

        破棄.Should().NotThrow();
    }

    /// <summary>整形した開始時刻と終了時刻をそれぞれの時刻欄に表示します。</summary>
    [Fact]
    public void 整形した開始時刻と終了時刻をそれぞれの時刻欄に表示します()
    {
        var 表示時刻 =
            from time in 終了済みの表示.FindAll("time")
            select time.TextContent;
        表示時刻.Should().Equal("2026/08/01 18:00", "2026/08/01 19:30");
    }

    /// <summary>開始と終了それぞれの時刻欄に対応するdatetime属性を設定します。</summary>
    [Fact]
    public void 開始と終了それぞれの時刻欄に対応するdatetime属性を設定します()
    {
        var 日時属性 =
            from time in 終了済みの表示.FindAll("time")
            select time.GetAttribute("datetime");

        日時属性.Should().Equal("2026-08-01T09:00:00.000+00:00", "2026-08-01T10:30:00.000+00:00");
    }

    /// <summary>記録中の作業時間は次の分に達すると表示が一分進みます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録中の作業時間は次の分に達すると表示が一分進みます()
    {
        clock.SetUtcNow(開始時刻.AddMinutes(90).AddSeconds(59));

        var tested = 記録中の表示;
        tested.Find(".time-record-duration-value").TextContent.Should().Be("1時間30分");

        await tested.InvokeAsync(() => clock.Advance(TimeSpan.FromSeconds(1)));

        tested.Find(".time-record-duration-value").TextContent.Should().Be("1時間31分");
    }

    /// <summary>終了済みの記録の作業時間を作業時間欄に表示します。</summary>
    [Fact]
    public void 終了済みの記録の作業時間を作業時間欄に表示します() =>
        終了済みの表示.Find(".time-record-duration-value").TextContent.Should().Be("1時間30分");

    /// <summary>記録を終了すると定期的な再描画を停止します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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
        記録中の表示.FindAll("time").Should().ContainSingle().Which.GetAttribute("datetime").Should().Be(
            "2026-08-01T09:00:00.000+00:00");
    }

    /// <summary>操作欄にだけ時刻のアクセシブルな名前を付けます。</summary>
    /// <param name="操作欄">true なら操作欄としてラベルを付け、false なら一覧の時刻表示としてラベルを付けません。</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 操作欄にだけ時刻のアクセシブルな名前を付けます(bool 操作欄)
    {
        var tested = Arrange表示(終了済みの記録, labelled: 操作欄);

        var 時刻のアクセシブルな名前 =
            from time in tested.FindAll("time")
            select time.GetAttribute("aria-label");
        時刻のアクセシブルな名前.Should().Equal(
            操作欄 ? "開始時刻" : null, 操作欄 ? "終了時刻" : null);
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定した記録とラベル設定を使い、時刻表示を描画します。</summary>
    /// <param name="record">開始、終了、経過時間の表示対象となる作業記録。</param>
    /// <param name="labelled">時刻のアクセシブルな名前を付ける操作欄として表示するか。</param>
    /// <returns>指定された記録とラベル設定による時刻表示の描画結果。</returns>
    IRenderedComponent<TimeRecordTimesView> Arrange表示(TimeRecord record, bool labelled = false) =>
        context.Render<TimeRecordTimesView>(
            it => it.Add(it => it.Record, record)
                .Add(it => it.Labelled, labelled));
}
