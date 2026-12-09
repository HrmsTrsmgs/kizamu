using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>記録中・待機中・未確認の各状態に応じた表示、操作可否、親への操作通知を検証します。</summary>
public sealed class TimeRecorderPanelTests : IDisposable
{
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>記録中の状態と時刻表示への受け渡しを検証する記録です。</summary>
    readonly TimeRecord 進行中の記録 = TimeRecord.Start(開始時刻);
    /// <summary>記録操作を親へ通知した回数です。</summary>
    int 呼び出し回数;

    /// <summary>記録のない操作可能な待機状態で描画する通常のパネルです。</summary>
    IRenderedComponent<TimeRecorderPanel> Tested => field ??= Arrangeパネル();

    /// <summary>時刻表示をスタブにして、操作欄から渡った記録と表示指定を検査できるようにします。</summary>
    public TimeRecorderPanelTests()
    {
        context.ComponentFactories.AddStub<TimeRecordTimesView>();
    }

    /// <summary>進行中の記録を渡すと「記録中」、記録がなければ「待機中」と表示することを確かめます。</summary>
    [Theory]
    [InlineData(false, "待機中")]
    [InlineData(true, "記録中")]
    public void 進行中の記録の有無に応じた状態を表示します(bool 記録中, string 状態表示)
    {
        var tested = Arrangeパネル(activeRecord: 記録中 ? 進行中の記録 : null);

        tested.Find(".status-badge").TextContent.Trim().Should().Be(状態表示);
    }

    /// <summary>進行中の記録があれば「記録を終了」、なければ「記録を開始」のボタンが表示されることを確かめます。</summary>
    [Theory]
    [InlineData(false, "記録を開始")]
    [InlineData(true, "記録を終了")]
    public void 進行中の記録の有無に応じた操作ボタンを表示します(bool 記録中, string ボタンの文言)
    {
        var tested = Arrangeパネル(activeRecord: 記録中 ? 進行中の記録 : null);

        tested.Find("button").TextContent.Should().Be(ボタンの文言);
    }

    /// <summary>記録操作が許可されている場合だけボタンを有効にします。</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 記録操作が許可されている場合だけボタンを有効にします(bool 操作できる)
    {
        var tested = Arrangeパネル(canOperate: 操作できる);

        tested.Find("button").HasAttribute("disabled").Should().Be(!操作できる);
    }

    /// <summary>最新状態が未確認の場合は再取得ボタンを表示せずページの再読み込みを案内します。</summary>
    [Fact]
    public void 最新状態が未確認の場合は再取得ボタンを表示せずページの再読み込みを案内します()
    {
        var tested = Arrangeパネル(isStateUnconfirmed: true);

        tested.Find("[role=alert]").TextContent.Should().Be(
            "通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。");
        tested.FindAll("button").Select(it => it.TextContent).Should().NotContain("再取得");
    }

    /// <summary>最新状態が確認できている場合は警告を表示しません。</summary>
    [Fact]
    public void 最新状態が確認できている場合は警告を表示しません()
    {
        Tested.FindAll("[role=alert]").Should().BeEmpty();
    }

    /// <summary>記録中はラベル付きの時刻表示に進行中の記録を渡します。</summary>
    [Fact]
    public void 記録中はラベル付きの時刻表示に進行中の記録を渡します()
    {
        var tested = Arrangeパネル(activeRecord: 進行中の記録);

        var 時刻表示 = tested.FindComponent<Stub<TimeRecordTimesView>>().Instance.Parameters;
        時刻表示.Get(it => it.Record).Should().BeSameAs(進行中の記録);
        時刻表示.Get(it => it.Labelled).Should().BeTrue();
    }

    /// <summary>待機中は時刻表示を配置しません。</summary>
    [Fact]
    public void 待機中は時刻表示を配置しません()
    {
        Tested.FindComponents<Stub<TimeRecordTimesView>>().Should().BeEmpty();
    }

    /// <summary>記録操作ボタンを一度クリックすると、親から渡した切り替え操作が一度だけ呼ばれることを確かめます。</summary>
    [Fact]
    public void 記録操作ボタンを押すと渡された操作を呼びます()
    {
        Tested.Find("button").Click();

        呼び出し回数.Should().Be(1);
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>記録・操作可否・未確認状態を指定し、親への操作通知回数を記録する操作欄を描画します。</summary>
    IRenderedComponent<TimeRecorderPanel> Arrangeパネル(
        TimeRecord? activeRecord = null,
        bool canOperate = true,
        bool isStateUnconfirmed = false) =>
        context.Render<TimeRecorderPanel>(
            parameters => parameters
                .Add(it => it.ActiveRecord, activeRecord)
                .Add(it => it.CanOperate, canOperate)
                .Add(it => it.IsStateUnconfirmed, isStateUnconfirmed)
                .Add(it => it.OnToggleRecording, () => 呼び出し回数++));
}
