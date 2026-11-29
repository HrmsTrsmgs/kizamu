using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

public sealed class TimeRecorderPanelTests : IDisposable
{
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    readonly BunitContext context = new();

    public TimeRecorderPanelTests()
    {
        context.ComponentFactories.AddStub<TimeRecordTimesView>();
    }

    [Theory]
    [InlineData(false, "待機中")]
    [InlineData(true, "記録中")]
    public void 進行中の記録の有無に応じた状態を表示します(bool 記録中, string 状態表示)
    {
        var tested = パネルを描画する(activeRecord: 記録中 ? TimeRecord.Start(開始時刻) : null);

        tested.Find(".status-badge").TextContent.Trim().Should().Be(状態表示);
    }

    [Theory]
    [InlineData(false, "記録を開始")]
    [InlineData(true, "記録を終了")]
    public void 進行中の記録の有無に応じた操作ボタンを表示します(bool 記録中, string ボタンの文言)
    {
        var tested = パネルを描画する(activeRecord: 記録中 ? TimeRecord.Start(開始時刻) : null);

        tested.Find("button").TextContent.Should().Be(ボタンの文言);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 記録操作が許可されている場合だけボタンを有効にします(bool 操作できる)
    {
        var tested = パネルを描画する(canOperate: 操作できる);

        tested.Find("button").HasAttribute("disabled").Should().Be(!操作できる);
    }

    [Fact]
    public void 最新状態が未確認の場合はページの再読み込みを案内します()
    {
        var tested = パネルを描画する(isStateUnconfirmed: true);

        tested.Find("[role=alert]").TextContent.Should().Be(
            "通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。");
        tested.FindAll("button").Select(it => it.TextContent).Should().NotContain("再取得");
    }

    [Fact]
    public void 最新状態が確認できている場合は警告を表示しません()
    {
        var tested = パネルを描画する();

        tested.FindAll("[role=alert]").Should().BeEmpty();
    }

    [Fact]
    public void 記録中はラベル付きの時刻表示に進行中の記録を渡します()
    {
        var 進行中の記録 = TimeRecord.Start(開始時刻);
        var tested = パネルを描画する(activeRecord: 進行中の記録);

        var 時刻表示 = tested.FindComponent<Stub<TimeRecordTimesView>>().Instance.Parameters;
        時刻表示.Get(it => it.Record).Should().BeSameAs(進行中の記録);
        時刻表示.Get(it => it.Labelled).Should().BeTrue();
    }

    [Fact]
    public void 待機中は時刻表示を配置しません()
    {
        var tested = パネルを描画する();

        tested.FindComponents<Stub<TimeRecordTimesView>>().Should().BeEmpty();
    }

    [Fact]
    public void 記録操作ボタンを押すと渡された操作を呼びます()
    {
        var 呼び出し回数 = 0;
        var tested = パネルを描画する(toggleRecording: () => 呼び出し回数++);

        tested.Find("button").Click();

        呼び出し回数.Should().Be(1);
    }

    IRenderedComponent<TimeRecorderPanel> パネルを描画する(
        TimeRecord? activeRecord = null,
        bool canOperate = true,
        bool isStateUnconfirmed = false,
        Action? toggleRecording = null) =>
        context.Render<TimeRecorderPanel>(
            parameters => parameters
                .Add(it => it.ActiveRecord, activeRecord)
                .Add(it => it.CanOperate, canOperate)
                .Add(it => it.IsStateUnconfirmed, isStateUnconfirmed)
                .Add(it => it.OnToggleRecording, toggleRecording ?? (() => { })));

    public void Dispose() => context.Dispose();
}
