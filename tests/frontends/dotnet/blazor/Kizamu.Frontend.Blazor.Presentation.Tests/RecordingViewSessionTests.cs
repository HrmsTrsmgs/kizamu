using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation;
using Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Presentation.Tests;

/// <summary>ログインごとの記録画面の独立性と本人の出力データの取得を検証します。</summary>
public sealed class RecordingViewSessionTests
{
    /// <summary>旧セッションの一覧取得または記録開始に遅れて返す進行中の作業です。</summary>
    static readonly TimeRecord 記録中の作業 = TimeRecord.Start(DateTimeOffset.Parse("2026-08-01T09:00:00Z"));
    /// <summary>記録サービスの終了応答に使う、同じ作業の終了後の状態です。</summary>
    static readonly TimeRecord 終了済みの作業 = 記録中の作業.End(記録中の作業.StartedAt.AddHours(1));
    /// <summary>新しいセッションが開かれた後に、以前の要求を完了できるサービスです。</summary>
    readonly StubTimeRecordGateway 前の記録サービス = new(記録中の作業, 終了済みの作業);
    /// <summary>応答が保留される記録サービスに対応した前のログイン状態です。</summary>
    readonly RecordingViewSession 前のセッション;
    /// <summary>旧セッションの遅延応答から独立していることを確認するログイン状態です。</summary>
    readonly RecordingViewSession 新しいセッション =
        new(new StubTimeRecordGateway(記録中の作業, 終了済みの作業), ProjectGatewayMocks.Create());

    /// <summary>各ケースで旧セッションと新しいセッションを独立して用意します。</summary>
    public RecordingViewSessionTests() => 前のセッション = new(前の記録サービス, ProjectGatewayMocks.Create());

    /// <summary>前のセッションの初回一覧が後から届いても新しいセッションの記録は変わりません。</summary>
    [Fact]
    public async Task 前のセッションの初回一覧が後から届いても新しいセッションの記録は変わりません()
    {
        var 応答 = 前の記録サービス.DelayListResponse();
        var 前の初回取得 = 前のセッション.Recorder.LoadAsync();
        await 新しいセッション.Recorder.LoadAsync();

        応答.SetResult([記録中の作業]);
        await 前の初回取得;

        前のセッション.Recorder.Records.Should().Equal(記録中の作業);
        新しいセッション.Recorder.Records.Should().BeEmpty();
    }

    /// <summary>前のセッションの開始結果が後から届いても新しいセッションの記録は変わりません。</summary>
    [Fact]
    public async Task 前のセッションの開始結果が後から届いても新しいセッションの記録は変わりません()
    {
        var 応答 = await ArrangeFor前のセッションの開始結果が後から届いても新しいセッションの記録は変わりません();

        var 前の開始操作 = 前のセッション.Recorder.ToggleRecordingAsync();
        await 新しいセッション.Recorder.LoadAsync();

        応答.SetResult(記録中の作業);
        await 前の開始操作;

        前のセッション.Recorder.Records.Should().Equal(記録中の作業);
        新しいセッション.Recorder.Records.Should().BeEmpty();
    }

    /// <summary>旧セッションの一覧取得を済ませ、開始要求の応答を後で返せるようにします。</summary>
    async Task<TaskCompletionSource<TimeRecord>> ArrangeFor前のセッションの開始結果が後から届いても新しいセッションの記録は変わりません()
    {
        var response = 前の記録サービス.DelayStartResponse();
        await 前のセッション.Recorder.LoadAsync();
        return response;
    }

    /// <summary>出力には進行中と終了済みの記録に加え、記録からは分からない登録プロジェクトも必要です。</summary>
    [Fact]
    public async Task 本人の出力データには全作業記録と記録のないものを含む全登録プロジェクトが揃います()
    {
        var (tested, 本人の作業記録, 登録プロジェクト) =
            ArrangeFor本人の出力データには全作業記録と記録のないものを含む全登録プロジェクトが揃います();

        var 出力データ = await tested.GetExportDataAsync();

        出力データ.TimeRecords.Should().BeEquivalentTo(本人の作業記録);
        出力データ.Projects.Should().BeEquivalentTo(登録プロジェクト);
    }

    /// <summary>本人の作業記録と登録プロジェクトをそれぞれのサービスから取得できるセッションを用意します。</summary>
    /// <returns>検証対象のセッションと、出力に含まれるはずの本人の作業記録と登録プロジェクト。</returns>
    static (
        RecordingViewSession tested,
        ImmutableArray<TimeRecord> 本人の作業記録,
        ImmutableArray<Project> 登録プロジェクト)
        ArrangeFor本人の出力データには全作業記録と記録のないものを含む全登録プロジェクトが揃います()
    {
        var 記録のあるプロジェクト = new Project("開発");
        var 記録のないプロジェクト = new Project("調査");
        var 進行中の記録 = TimeRecord.Start(終了済みの作業.StartedAt.AddDays(1), 記録のあるプロジェクト);
        ImmutableArray<TimeRecord> 本人の作業記録 = [終了済みの作業, 進行中の記録];
        ImmutableArray<Project> 登録プロジェクト = [記録のあるプロジェクト, 記録のないプロジェクト];
        var tested = Arrange出力用セッション(本人の作業記録, 登録プロジェクト);

        return (tested, 本人の作業記録, 登録プロジェクト);
    }

    /// <summary>記録サービスがIDだけで表した所属先を、同名の登録プロジェクトから区別します。</summary>
    [Fact]
    public async Task 出力する作業記録の所属先は登録一覧の同じIDのプロジェクトを参照します()
    {
        var (tested, 登録済みの所属先) = ArrangeFor出力する作業記録の所属先は登録一覧の同じIDのプロジェクトを参照します();

        var 出力データ = await tested.GetExportDataAsync();

        出力データ.TimeRecords.Single().Project.Should().BeSameAs(登録済みの所属先);
    }

    /// <summary>記録の所属先と同じIDを持つプロジェクトを、同名の別プロジェクトの後に登録します。</summary>
    /// <returns>検証対象のセッションと登録一覧に含めた所属先。</returns>
    static (RecordingViewSession tested, Project 登録済みの所属先)
        ArrangeFor出力する作業記録の所属先は登録一覧の同じIDのプロジェクトを参照します()
    {
        const string projectId = "project-2";
        var 登録済みの所属先 = new Project("開発", projectId);
        var 同名の別プロジェクト = new Project("開発", "project-1");
        var 作業記録 = 記録中の作業.AssignProject(new Project(projectId, projectId));

        return (Arrange出力用セッション([作業記録], [同名の別プロジェクト, 登録済みの所属先]), 登録済みの所属先);
    }

    /// <summary>本人の作業記録と登録プロジェクトをそれぞれの一覧サービスから取得できるようにします。</summary>
    static RecordingViewSession Arrange出力用セッション(
        ImmutableArray<TimeRecord> 本人の作業記録,
        ImmutableArray<Project> 登録プロジェクト) =>
        new(
            new StubTimeRecordGateway(記録中の作業, 終了済みの作業) { Records = 本人の作業記録 },
            ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(登録プロジェクト)));
}
