using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>開始・終了時刻の表示とHTML属性、記録中の経過時間の更新・停止、実質時間の欄の表示、時間の欄の見出しの切り替え（実時間／作業時間）を検証します。</summary>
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

    /// <summary>終了時刻を指定し、経過時間が現在時刻に左右されない表示を用意します。</summary>
    IRenderedComponent<TimeRecordTimesView> 終了済みの表示 => field ??= Arrange表示(終了済みの記録);
    /// <summary>終了時刻を指定せず、時計を進めて経過時間を更新できる表示を用意します。</summary>
    IRenderedComponent<TimeRecordTimesView> 記録中の表示 => field ??= Arrange表示(進行中の記録);
    /// <summary>パラメーターの初期化や描画をする前の表示です。</summary>
    TimeRecordTimesView 未初期化の表示 => field ??= ActivatorUtilities.CreateInstance<TimeRecordTimesView>(context.Services);

    /// <summary>終了済みの記録の時刻表示全体を、空白を除いた文字列で取得します。</summary>
    string 終了済みの表示の文字列 =>
        string.Concat(
            終了済みの表示.Find(".time-record-times").TextContent.Where(it => !char.IsWhiteSpace(it)));

    /// <summary>表示用の時計を差し替え、経過時間の更新をテストから進められるようにします。</summary>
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

    /// <summary>実質時間を渡すと、その時間を「実質時間」の欄に表示します。</summary>
    [Fact(Skip = "実質時間 6: 時刻表示の部品に実質時間を渡すと「実質時間」の欄を表示する契約の確認です。部品の表示契約をテストで固定するときに解除する")]
    public void 実質時間を渡すと実質時間の欄にその時間を表示します()
    {
        終了済みの表示.Render(it => it.Add(it => it.ApportionedDuration, TimeSpan.FromMinutes(45)));

        終了済みの表示の文字列.Should().Contain("実質時間0時間45分");
    }

    /// <summary>実質時間がない場合は、実質時間の欄を表示しません。</summary>
    [Fact(Skip = "実質時間 7: 実質時間がnullなら欄を表示しない契約の確認です。実質時間がない記録の非表示をテストで固定するときに解除する")]
    public void 実質時間がnullなら実質時間の欄を表示しません() =>
        終了済みの表示の文字列.Should().NotContain("実質時間");

    /// <summary>実質時間を渡すと、作業時間の欄に代えて、按分前の時間を「実時間」の欄に表示します。</summary>
    [Fact(Skip = "実質時間 9: 時刻表示の部品に実質時間を渡すと「作業時間」の欄を「実時間」の欄に置き換える契約の確認です。部品の表示契約をテストで固定するときに解除する")]
    public void 実質時間を渡すと作業時間の欄の代わりに実時間の欄を表示します()
    {
        終了済みの表示.Render(it => it.Add(it => it.ApportionedDuration, TimeSpan.FromMinutes(45)));

        終了済みの表示の文字列.Should().Contain("実時間1時間30分").And.NotContain("作業時間");
    }

    /// <summary>終了済みの記録でも、実質時間を渡されなければ時間の欄の見出しは「作業時間」のままです。</summary>
    [Fact(Skip = "実質時間 10: 実質時間を渡さなければ見出しが「作業時間」のままになる契約の確認です。実質時間がない記録の表示をテストで固定するときに解除する")]
    public void 実質時間がなければ時間の欄の見出しは作業時間のままです() =>
        終了済みの表示の文字列.Should().Contain("作業時間").And.NotContain("実時間");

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
        記録中の表示.FindAll("time").Should().ContainSingle().Which.GetAttribute("datetime").Should().Be(
            "2026-08-01T09:00:00.000+00:00");
    }

    /// <summary>操作欄にだけ時刻のアクセシブルな名前を付けます。</summary>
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
    IRenderedComponent<TimeRecordTimesView> Arrange表示(TimeRecord record, bool labelled = false) =>
        context.Render<TimeRecordTimesView>(
            it => it.Add(it => it.Record, record)
                .Add(it => it.Labelled, labelled));
}
