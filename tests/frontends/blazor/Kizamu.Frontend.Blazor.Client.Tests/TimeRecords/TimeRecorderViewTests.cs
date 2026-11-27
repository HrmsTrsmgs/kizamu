using System.Collections.Immutable;
using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

using static TimeRecordGatewayMocks;

public sealed class TimeRecorderViewTests : IDisposable
{
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    static readonly DateTimeOffset 終了時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
    readonly TimeRecord 開始した記録 = new(記録ID, 開始時刻, null);
    readonly TimeRecord 終了した記録 = new(記録ID, 開始時刻, 終了時刻);
    readonly BunitContext context = new();
    readonly Mock<ITimeRecordGateway> service = 一覧を返す記録サービスを用意する([]);

    IRenderedComponent<TimeRecorderView> Tested =>
        field ??= context.Render<TimeRecorderView>(
            parameters => parameters.Add(it => it.ViewModel, new TimeRecorderViewModel(service.Object)));

    public TimeRecorderViewTests()
    {
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(終了時刻));
        記録の開始時と終了時の応答を設定する();
    }

    [Fact]
    public void 初回一覧の応答を待つ間は開始ボタンが無効で取得後は有効になります()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<TimeRecord>>();
        一覧の応答を保留する(応答.Task);

        Tested.Find(".record-button").HasAttribute("disabled").Should().BeTrue();

        応答.SetResult([]);
        Tested.WaitForAssertion(() => Tested.Find(".record-button").HasAttribute("disabled").Should().BeFalse());
    }

    [Fact]
    public void 初回一覧の取得に失敗するとページの再読み込みを案内して記録操作を無効にします()
    {
        一覧取得を失敗させる();

        Tested.Find("[role=alert]").TextContent.Should().Contain("再読み込み");
        Tested.Find(".record-button").HasAttribute("disabled").Should().BeTrue();
        Tested.FindAll("button").Select(it => it.TextContent).Should().NotContain("再取得");
    }

    [Fact]
    public async Task 開始ボタンを押すと確定した記録の開始時刻と終了ボタンを表示します()
    {
        await Tested.Find(".record-button").ClickAsync(new());

        Tested.Find(".recorder-panel .record-button").TextContent.Should().Be("記録を終了");
        Tested.Find(".recorder-action time[aria-label='開始時刻']").TextContent.Should().Be("2026/08/01 18:00");
        Tested.FindAll("ul[aria-label='作業記録一覧'] li").Should().ContainSingle();
        開始要求を確認する(Times.Once());
    }

    [Fact]
    public void 初回一覧に記録中の作業があると操作欄にも開始時刻を表示します()
    {
        一覧の応答を設定する(service, [開始した記録]);

        Tested.Find(".recorder-action time[aria-label='開始時刻']").TextContent.Should().Be("2026/08/01 18:00");
        Tested.Find(".record-button").TextContent.Should().Be("記録を終了");
    }

    [Fact]
    public async Task 終了後は操作欄が待機中になり一覧にだけ終了時刻と作業時間を表示します()
    {
        await Tested.Find(".record-button").ClickAsync(new());

        await Tested.Find(".record-button").ClickAsync(new());

        Tested.Find(".recorder-panel .status-badge").TextContent.Trim().Should().Be("待機中");
        Tested.Find(".recorder-panel .record-button").TextContent.Should().Be("記録を開始");
        Tested.FindAll(".recorder-action time").Should().BeEmpty();
        Tested.FindAll(".recorder-action .time-record-duration-value").Should().BeEmpty();
        var 行 = Tested.Find("ul[aria-label='作業記録一覧'] li");
        行.TextContent.Should().Contain("2026/08/01 19:30").And.Contain("1時間30分");
        終了要求を確認する(開始した記録, Times.Once());
    }

    [Fact]
    public async Task 記録操作の失敗後は最新状態の未確認とページの再読み込みを案内して記録操作を無効にします()
    {
        開始を失敗させる();

        await Tested.Find(".record-button").ClickAsync(new());

        Tested.Find("[role=alert]").TextContent.Should().Contain("確認").And.Contain("再読み込み");
        Tested.Find(".record-button").HasAttribute("disabled").Should().BeTrue();
        Tested.FindAll("button").Select(it => it.TextContent).Should().NotContain("再取得");
    }

    void 一覧の応答を保留する(Task<ImmutableArray<TimeRecord>> response) =>
        service.Setup(it => it.GetTimeRecordsAsync()).Returns(response);

    void 一覧取得を失敗させる() =>
        service.Setup(it => it.GetTimeRecordsAsync()).ThrowsAsync(new HttpRequestException());

    void 記録の開始時と終了時の応答を設定する()
    {
        service.Setup(it => it.StartTimeRecordAsync()).ReturnsAsync(開始した記録);
        service.Setup(it => it.EndTimeRecordAsync(開始した記録)).ReturnsAsync(終了した記録);
    }

    void 開始を失敗させる() =>
        service.Setup(it => it.StartTimeRecordAsync()).ThrowsAsync(new HttpRequestException());

    void 開始要求を確認する(Times times) =>
        service.Verify(it => it.StartTimeRecordAsync(), times);

    void 終了要求を確認する(TimeRecord record, Times times) =>
        service.Verify(it => it.EndTimeRecordAsync(record), times);

    public void Dispose() => context.Dispose();
}
