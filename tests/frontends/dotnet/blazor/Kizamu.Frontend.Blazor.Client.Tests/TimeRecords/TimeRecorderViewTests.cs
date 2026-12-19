using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

using static TimeRecordGatewayMocks;

/// <summary>一覧取得・記録操作の結果を操作パネルと一覧へ反映し、選択したタブに応じて切り替えることを検証します。</summary>
public sealed class TimeRecorderViewTests : IDisposable
{
    /// <summary>開始時と終了時の応答が同じ作業を指すか比較するための固定識別子です。</summary>
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>記録の終了結果や経過時間の期待値に使う固定の時刻です。</summary>
    static readonly DateTimeOffset 終了時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
    /// <summary>終了時刻が未設定の、開始済みの作業を表す応答データです。</summary>
    readonly TimeRecord 開始した記録 = new(記録ID, 開始時刻, null);
    /// <summary>同じ記録が終了した状態を、固定の終了時刻で表す応答データです。</summary>
    readonly TimeRecord 終了した記録 = new(記録ID, 開始時刻, 終了時刻);
    /// <summary>記録画面で選択する通常のプロジェクトです。</summary>
    readonly Project プロジェクトA = new("プロジェクトA", "project-a");

    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>一覧や記録操作への応答をテストから指定できる記録サービスです。</summary>
    readonly Mock<ITimeRecordGateway> service = 一覧を返す記録サービスを用意する([]);

    /// <summary>ケース中の操作と検証に使い回す、初回アクセス時に描画した画面です。</summary>
    IRenderedComponent<TimeRecorderView> Tested => field ??= Arrange記録画面の描画();

    /// <summary>記録画面から操作欄に渡された現在の記録、操作可否、開始・終了操作を読み取ります。</summary>
    CapturedParameterView<TimeRecorderPanel> 操作パネル =>
        Tested.FindComponent<Stub<TimeRecorderPanel>>().Instance.Parameters;

    /// <summary>記録画面が一覧部品に渡した作業記録を表示順で取得します。</summary>
    IReadOnlyList<TimeRecord> 一覧の記録 =>
        Tested.FindComponent<Stub<TimeRecordListView>>().Instance.Parameters.Get(it => it.Records);

    /// <summary>一覧と操作欄に渡された記録・状態を観測でき、既定の進行中記録の終了要求に終了結果が返る前提を用意します。</summary>
    public TimeRecorderViewTests()
    {
        context.ComponentFactories.AddStub<TimeRecorderPanel>();
        context.ComponentFactories.AddStub<TimeRecordListView>();
        service.Setup(it => it.EndTimeRecordAsync(開始した記録)).ReturnsAsync(終了した記録);
    }

    /// <summary>初回取得中は操作不可を渡し取得後は操作可能を渡します。</summary>
    [Fact]
    public void 初回取得中は操作不可を渡し取得後は操作可能を渡します()
    {
        var 応答 = Arrange一覧応答の保留(service);

        操作パネル.Get(it => it.CanOperate).Should().BeFalse();

        応答.SetResult([]);
        Tested.WaitForAssertion(() => 操作パネル.Get(it => it.CanOperate).Should().BeTrue());
    }

    /// <summary>パネルから記録を終了すると操作対象を解除し終了した記録を一覧に渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task パネルから記録を終了すると操作対象を解除し終了した記録を一覧に渡します()
    {
        Arrange進行中の記録を含む一覧();
        操作パネル.Get(it => it.ActiveRecord).Should().BeSameAs(開始した記録);

        await パネルの記録操作を呼ぶ();

        操作パネル.Get(it => it.ActiveRecord).Should().BeNull();
        一覧の記録.Should().ContainSingle().Which.Should().BeSameAs(終了した記録);
    }

    /// <summary>最新状態が未確認であれば未確認と操作不可をパネルに渡します。</summary>
    [Fact]
    public void 最新状態が未確認であれば未確認と操作不可をパネルに渡します()
    {
        一覧の応答を失敗させる(service, new HttpRequestException());

        操作パネル.Get(it => it.IsStateUnconfirmed).Should().BeTrue();
        操作パネル.Get(it => it.CanOperate).Should().BeFalse();
    }

    /// <summary>プロジェクト選択中は未指定の記録を一覧から隠し未指定に戻ると再取得せず同じ記録を渡します。</summary>
    [Fact]
    public void プロジェクト選択中は未指定の記録を一覧から隠し未指定に戻ると再取得せず同じ記録を渡します()
    {
        Arrange進行中の記録を含む一覧();

        Tested.Render(parameters => parameters.Add(it => it.SelectedProject, プロジェクトA));

        一覧の記録.Should().BeEmpty();

        Tested.Render(parameters => parameters.Add(it => it.SelectedProject, (Project?)null));

        一覧の記録.Should().ContainSingle().Which.Should().BeSameAs(開始した記録);
        service.ShouldHaveReceivedListRequest(Times.Once());
    }

    /// <summary>未指定で記録中に待機中のプロジェクトを選ぶと、選択先、進行中の記録がない状態、開始可能をパネルに渡し、未指定に戻ると元の進行中の記録を渡します。</summary>
    [Fact]
    public void 未指定で記録中に待機中のプロジェクトを選ぶとパネルに選択先と開始可能な状態を渡し未指定に戻ると元の進行中の記録を渡します()
    {
        Arrange進行中の記録を含む一覧();

        Tested.Render(parameters => parameters.Add(it => it.SelectedProject, プロジェクトA));

        操作パネル.Get(it => it.SelectedProject).Should().BeSameAs(Tested.Instance.SelectedProject);
        操作パネル.Get(it => it.ActiveRecord).Should().BeNull();
        操作パネル.Get(it => it.CanOperate).Should().BeTrue();

        Tested.Render(parameters => parameters.Add(it => it.SelectedProject, (Project?)null));

        操作パネル.Get(it => it.ActiveRecord).Should().BeSameAs(開始した記録);
    }

    /// <summary>パネルからの開始・終了操作を通知し、記録画面に反映します。</summary>
    /// <returns>パネルの開始または終了通知から画面側の記録操作を処理するタスク。</returns>
    Task パネルの記録操作を呼ぶ() =>
        Tested.InvokeAsync(() => 操作パネル.Get(it => it.OnToggleRecording).InvokeAsync());

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>初回一覧と記録操作の応答を制御でき、子表示部品に渡る状態を観測できる記録画面を用意します。</summary>
    /// <returns>描画済みの記録画面。設定した記録サービスの応答に応じて状態が変わります。</returns>
    IRenderedComponent<TimeRecorderView> Arrange記録画面の描画()
    {
        var recorder = new TimeRecorderViewModel(service.Object);
        return context.Render<TimeRecorderView>(
            parameters => parameters
                .Add(it => it.ViewModel, recorder)
                .Add(it => it.OnLoad, recorder.LoadAsync)
                .Add(it => it.OnToggleRecording, recorder.ToggleRecordingAsync));
    }

    /// <summary>初回取得で既定の進行中の記録を返すようにします。</summary>
    void Arrange進行中の記録を含む一覧() => 一覧の応答を設定する(service, [開始した記録]);
}
