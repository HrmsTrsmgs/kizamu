using System.Collections.Immutable;
using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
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

    CapturedParameterView<TimeRecorderPanel> 操作パネル =>
        Tested.FindComponent<Stub<TimeRecorderPanel>>().Instance.Parameters;

    IReadOnlyList<TimeRecord> 一覧の記録 =>
        Tested.FindComponent<Stub<TimeRecordListView>>().Instance.Parameters.Get(it => it.Records);

    public TimeRecorderViewTests()
    {
        context.ComponentFactories.AddStub<TimeRecorderPanel>();
        context.ComponentFactories.AddStub<TimeRecordListView>();
    }

    [Fact]
    public void 初回取得中は操作不可を渡し取得後は操作可能を渡します()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<TimeRecord>>();
        一覧の応答を保留する(応答.Task);

        操作パネル.Get(it => it.CanOperate).Should().BeFalse();

        応答.SetResult([]);
        Tested.WaitForAssertion(() => 操作パネル.Get(it => it.CanOperate).Should().BeTrue());
    }

    [Fact]
    public async Task パネルから記録を終了すると操作対象を解除し終了した記録を一覧に渡します()
    {
        一覧の応答を設定する(service, [開始した記録]);
        終了時の応答を設定する();
        操作パネル.Get(it => it.ActiveRecord).Should().BeSameAs(開始した記録);

        await パネルの記録操作を呼ぶ();

        操作パネル.Get(it => it.ActiveRecord).Should().BeNull();
        一覧の記録.Should().ContainSingle().Which.Should().BeSameAs(終了した記録);
    }

    [Fact]
    public void 最新状態が未確認であれば未確認と操作不可をパネルに渡します()
    {
        初回一覧の取得を失敗させる();

        操作パネル.Get(it => it.IsStateUnconfirmed).Should().BeTrue();
        操作パネル.Get(it => it.CanOperate).Should().BeFalse();
    }

    [Fact]
    public void プロジェクト選択中は未指定の記録を隠し未指定に戻ると再取得せず同じ記録を渡します()
    {
        一覧の応答を設定する(service, [開始した記録]);

        Tested.Render(parameters => parameters.Add(it => it.SelectedProject, new Project("プロジェクトA")));

        Tested.FindComponents<Stub<TimeRecorderPanel>>().Should().BeEmpty();
        Tested.FindComponents<Stub<TimeRecordListView>>().Should().BeEmpty();
        Tested.Find("p").TextContent.Should().Be("プロジェクトへの記録の関連付けは未実装です。");

        Tested.Render(parameters => parameters.Add(it => it.SelectedProject, (Project?)null));

        操作パネル.Get(it => it.ActiveRecord).Should().BeSameAs(開始した記録);
        一覧の記録.Should().ContainSingle().Which.Should().BeSameAs(開始した記録);
        service.ShouldHaveReceivedListRequest(Times.Once());
    }

    void 一覧の応答を保留する(Task<ImmutableArray<TimeRecord>> response) =>
        service.Setup(it => it.GetTimeRecordsAsync()).Returns(response);

    void 終了時の応答を設定する() =>
        service.Setup(it => it.EndTimeRecordAsync(開始した記録)).ReturnsAsync(終了した記録);

    void 初回一覧の取得を失敗させる() =>
        service.Setup(it => it.GetTimeRecordsAsync()).ThrowsAsync(new HttpRequestException());

    Task パネルの記録操作を呼ぶ() =>
        Tested.InvokeAsync(() => 操作パネル.Get(it => it.OnToggleRecording).InvokeAsync());

    public void Dispose() => context.Dispose();
}
