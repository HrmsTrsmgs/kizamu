using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

/// <summary>初回一覧・開始・終了の応答に応じた記録の並び、操作可否、再認証の状態を検証します。</summary>
public sealed class TimeRecorderViewModelTests
{
    /// <summary>開始時と終了時の応答が同じ作業を指すか比較するための固定識別子です。</summary>
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>記録の終了結果や経過時間の期待値に使う固定の時刻です。</summary>
    static readonly DateTimeOffset 終了時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
    /// <summary>進行中の作業を終了しても一覧から失われないことを確かめる既存の履歴です。</summary>
    readonly TimeRecord 過去の記録 = TimeRecord.Start(開始時刻.AddHours(-2)).End(開始時刻.AddHours(-1));
    /// <summary>所属付きの記録に用いる通常のプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>開発とは異なる所属先として扱うプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");
    /// <summary>識別子がdevelopmentのプロジェクトに属する記録です。</summary>
    readonly TimeRecord 開発の記録;
    /// <summary>開発とは別の調査プロジェクトに属する記録です。</summary>
    readonly TimeRecord 調査の記録;
    /// <summary>開始した記録より後にある終了済みの履歴です。</summary>
    readonly TimeRecord 後の履歴 = TimeRecord.Start(開始時刻.AddMinutes(10)).End(開始時刻.AddMinutes(20));
    /// <summary>一件目を終了した後に次に開始する通常の記録です。</summary>
    readonly TimeRecord 次の記録 = TimeRecord.Start(終了時刻);
    /// <summary>通常の待機状態で取得する終了済みの履歴だけの一覧です。</summary>
    readonly ImmutableArray<TimeRecord> 履歴だけの一覧;
    /// <summary>通常の記録中の状態で取得する履歴と進行中の作業の一覧です。</summary>
    readonly ImmutableArray<TimeRecord> 進行中の記録を含む一覧;

    /// <summary>一覧や記録操作への応答をテストから指定できる記録サービスです。</summary>
    readonly StubTimeRecordGateway service = new(new(記録ID, 開始時刻, null), new(記録ID, 開始時刻, 終了時刻));
    /// <summary>応答待ちと操作後の一覧・操作可否をサービスの応答に合わせて確認する画面状態です。</summary>
    readonly TimeRecorderViewModel tested;

    /// <summary>一覧と記録操作の応答を制御できる、初回一覧取得前の状態を用意します。</summary>
    public TimeRecorderViewModelTests()
    {
        開発の記録 = new(Guid.NewGuid(), 開始時刻, 終了時刻, 開発);
        調査の記録 = new(Guid.NewGuid(), 開始時刻, 終了時刻, 調査);
        履歴だけの一覧 = [過去の記録];
        進行中の記録を含む一覧 = [過去の記録, service.StartedRecord];
        tested = new(service);
    }

    /// <summary>プロジェクトの名前ではなく識別子で記録の所属を照合します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 選んだプロジェクトと同じ識別子を持つ所属の記録だけを取得できます()
    {
        await Arrange初回一覧([過去の記録, 開発の記録, 調査の記録]);

        tested.RecordsFor(new Project("別の名前", "development")).Should().Equal(開発の記録);
    }

    /// <summary>所属のある記録とない記録が一覧にあるとき、未指定では所属のない記録だけを取得できることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 未指定を選ぶと所属のない記録だけを取得できます()
    {
        await Arrange初回一覧([開発の記録, 過去の記録]);

        tested.RecordsFor(null).Should().Equal(過去の記録);
    }

    /// <summary>同時に記録中のプロジェクトごとに、所属する進行中記録を操作対象として取得できます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 複数のプロジェクトで記録中ならそれぞれの操作対象を取得できます()
    {
        var 開発の進行中記録 = Arrange進行中の記録(開発);
        var 調査の進行中記録 = Arrange進行中の記録(調査);
        await Arrange初回一覧([開発の進行中記録, 調査の進行中記録]);

        tested.ActiveRecordFor(調査).Should().Be(調査の進行中記録);
        tested.ActiveRecordFor(開発).Should().Be(開発の進行中記録);
    }

    /// <summary>複数のプロジェクトが記録中でも、パネルには選んだプロジェクトの記録と終了できる状態を返します。</summary>
    /// <returns>一覧取得と選択中のパネル状態の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-パネル-01 指定先が記録中の表示は未検証です。選んだ記録と操作可否を直接確認するときに解除します。")]
    public async Task 記録中のプロジェクトを選ぶとパネルはその記録を表示して終了を受け付けます()
    {
        var 調査の進行中記録 = Arrange進行中の記録(調査);
        await Arrange初回一覧([Arrange進行中の記録(開発), 調査の進行中記録]);

        var (進行中の記録, 操作可能) = tested.PanelStateFor(調査);

        進行中の記録.Should().Be(調査の進行中記録);
        操作可能.Should().BeTrue();
    }

    /// <summary>別のプロジェクトが記録中でも、指定先が待機中なら表示対象はなく記録操作もできません。</summary>
    /// <returns>一覧取得と待機中のパネル状態の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-パネル-02 指定先が待機中の表示は未検証です。表示対象がなく操作できないことを直接確認するときに解除します。")]
    public async Task 待機中のプロジェクトを選ぶとパネルには進行中の記録がなく操作できません()
    {
        await Arrange初回一覧([Arrange進行中の記録(開発), 調査の記録]);

        var (進行中の記録, 操作可能) = tested.PanelStateFor(調査);

        進行中の記録.Should().BeNull();
        操作可能.Should().BeFalse();
    }

    /// <summary>終了応答が届くまで対象の記録をパネルに残し、追加の操作を受け付けないことを確認します。</summary>
    /// <returns>終了要求中のパネル状態を検証し、終了操作が完了するまでのタスク。</returns>
    [Fact(Skip = "07-パネル-03 操作中の指定先の表示は未検証です。終了応答を待つ間の表示と操作不可を直接確認するときに解除します。")]
    public async Task 選んだプロジェクトの終了応答を待つ間はパネルにその記録を表示したまま操作できません()
    {
        var 調査の進行中記録 = Arrange進行中の記録(調査);
        await Arrange初回一覧([調査の進行中記録]);
        var 応答 = service.DelayEndResponse();
        var 終了 = tested.ToggleRecordingAsync(調査);

        var (進行中の記録, 操作可能) = tested.PanelStateFor(調査);

        応答.SetResult(調査の進行中記録.End(終了時刻));
        await 終了;
        進行中の記録.Should().Be(調査の進行中記録);
        操作可能.Should().BeFalse();
    }

    /// <summary>未指定では所属を問わず一覧で最初の進行中の記録をパネルに返し、記録操作を受け付けます。</summary>
    /// <returns>一覧取得と未指定のパネル状態の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-パネル-04 未指定時の表示は未検証です。一覧全体から選ぶ表示対象と操作可否を直接確認するときに解除します。")]
    public async Task 未指定のパネルは一覧全体で最初の進行中の記録を表示して操作を受け付けます()
    {
        var 開発の進行中記録 = Arrange進行中の記録(開発);
        await Arrange初回一覧([過去の記録, 開発の進行中記録, service.StartedRecord]);

        var (進行中の記録, 操作可能) = tested.PanelStateFor(null);

        進行中の記録.Should().Be(開発の進行中記録);
        操作可能.Should().BeTrue();
    }

    /// <summary>初回一覧を取得する前は記録の開始を要求できません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回一覧を取得する前は記録の開始を要求できません()
    {
        await tested.ToggleRecordingAsync();

        service.StartCount.Should().Be(0);
        tested.CanOperate.Should().BeFalse();
    }

    /// <summary>初回一覧の応答を待つ間は開始要求を送らず取得後に操作可能になります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回一覧の応答を待つ間は開始要求を送らず取得後に操作可能になります()
    {
        var 応答 = service.DelayListResponse();
        var 読み込み = tested.LoadAsync();

        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();
        service.StartCount.Should().Be(0);

        応答.SetResult([]);
        await 読み込み;

        tested.CanOperate.Should().BeTrue();
    }

    /// <summary>初回一覧の通信失敗では再ログインを求めず最新状態を未確認にし、記録開始要求が送られないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回一覧の通信取得に失敗すると再ログインではなく最新状態を未確認にして開始を要求できなくします()
    {
        Arrange初回一覧の失敗(new HttpRequestException());

        await tested.LoadAsync();

        tested.IsStateUnconfirmed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();
        service.StartCount.Should().Be(0);
    }

    /// <summary>初回取得した記録は応答順で一覧に並びます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回取得した記録は応答順で一覧に並びます()
    {
        service.Records = 進行中の記録を含む一覧;

        await tested.LoadAsync();

        tested.Records.Should().Equal(過去の記録, service.StartedRecord);
    }

    /// <summary>初回一覧に記録中の作業があると操作欄にその記録を表示し操作可能になります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回一覧に記録中の作業があると操作欄にその記録を表示し操作可能になります()
    {
        service.Records = 進行中の記録を含む一覧;

        await tested.LoadAsync();

        tested.ActiveRecord.Should().Be(service.StartedRecord);
        tested.CanOperate.Should().BeTrue();
    }

    /// <summary>記録を開始すると確定した記録を一覧の末尾と操作欄に反映します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録を開始すると確定した記録を一覧の末尾と操作欄に反映します()
    {
        await Arrange初回一覧(履歴だけの一覧);

        await tested.ToggleRecordingAsync();

        service.StartCount.Should().Be(1);
        tested.Records.Should().Equal(過去の記録, service.StartedRecord);
        tested.ActiveRecord.Should().Be(service.StartedRecord);
    }

    /// <summary>別のプロジェクトで記録中でも、選んだプロジェクトを対象に開始を要求します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 別のプロジェクトで記録中でも選んだプロジェクトへ開始を求めます()
    {
        await ArrangeFor別のプロジェクトで記録中でも選んだプロジェクトへ開始を求めます(
            開発,
            調査);

        await tested.ToggleRecordingAsync(調査);

        service.StartProjectRequests.Should().Equal(調査);
    }

    /// <summary>別のプロジェクトが記録中で、選んだプロジェクトでは記録開始でき、その開始結果が返る状態を用意します。</summary>
    /// <param name="activeProject">既に別の進行中記録を持つプロジェクト。</param>
    /// <param name="selectedProject">今回の記録開始要求で指定するプロジェクト。</param>
    /// <returns>別のプロジェクトが記録中で、指定先の開始を要求できる状態になった時点で完了するタスク。</returns>
    async Task ArrangeFor別のプロジェクトで記録中でも選んだプロジェクトへ開始を求めます(
        Project activeProject,
        Project selectedProject)
    {
        await Arrange初回一覧([Arrange進行中の記録(activeProject)]);
        service.StartedRecord = Arrange進行中の記録(selectedProject);
    }

    /// <summary>初回一覧で記録中だった記録を終了すると元の位置で更新し他の履歴は残ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回一覧で記録中だった記録を終了すると元の位置で更新し他の履歴は残ります()
    {
        await Arrange初回一覧([過去の記録, service.StartedRecord, 後の履歴]);

        await tested.ToggleRecordingAsync();

        service.EndRequests.Should().Equal(service.StartedRecord);
        tested.Records.Should().Equal(過去の記録, service.EndedRecord, 後の履歴);
    }

    /// <summary>複数のプロジェクトで記録中に、選んだプロジェクトの進行中記録だけを対象として終了を要求します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 複数のプロジェクトで記録中に操作すると選んだプロジェクトの記録だけに終了を要求します()
    {
        var 調査の進行中記録 = Arrange進行中の記録(調査);
        await ArrangeFor複数のプロジェクトで記録中に操作すると選んだプロジェクトの記録だけに終了を要求します(
            開発,
            調査の進行中記録);

        await tested.ToggleRecordingAsync(調査);

        service.EndRequests.Should().Equal(調査の進行中記録);
    }

    /// <summary>両方のプロジェクトが記録中で、選んだ記録を終了できる状態を用意します。</summary>
    /// <param name="otherProject">選択した記録とは別の進行中記録を用意する所属先。</param>
    /// <param name="selectedRecord">選択したプロジェクトの進行中記録。今回の終了要求の対象。</param>
    /// <returns>二つのプロジェクトが記録中で、選んだ記録の終了を要求できる状態になった時点で完了するタスク。</returns>
    async Task ArrangeFor複数のプロジェクトで記録中に操作すると選んだプロジェクトの記録だけに終了を要求します(
        Project otherProject,
        TimeRecord selectedRecord)
    {
        await Arrange初回一覧([Arrange進行中の記録(otherProject), selectedRecord]);
        service.EndResponse = Task.FromResult(selectedRecord.End(終了時刻));
    }

    /// <summary>この画面で開始した記録を終了すると操作欄は待機中になり次の記録を開始できます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task この画面で開始した記録を終了すると操作欄は待機中になり次の記録を開始できます()
    {
        await Arrange初回一覧(履歴だけの一覧);
        await tested.ToggleRecordingAsync();

        await tested.ToggleRecordingAsync();

        service.EndRequests.Should().Equal(service.StartedRecord);
        tested.ActiveRecord.Should().BeNull();

        service.StartedRecord = 次の記録;
        await tested.ToggleRecordingAsync();

        tested.Records.Should().Equal(過去の記録, service.EndedRecord, service.StartedRecord);
        tested.ActiveRecord.Should().Be(service.StartedRecord);
    }

    /// <summary>記録開始の通信中は追加要求を送らず応答後に操作を許可します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始の通信中は追加要求を送らず応答後に操作を許可します()
    {
        var 応答 = await ArrangeFor記録開始の通信中は追加要求を送らず応答後に操作を許可します();

        var 操作 = tested.ToggleRecordingAsync();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();

        service.StartCount.Should().Be(1);
        service.EndRequests.Should().BeEmpty();
        応答.SetResult(service.StartedRecord);
        await 操作;
        tested.CanOperate.Should().BeTrue();
    }

    /// <summary>終了済みの履歴だけがある待機状態で、開始要求の応答を後から完了できる前提を用意します。</summary>
    /// <returns>終了済みの履歴だけを取得した後に、開始応答を手動で完了させるための完了源を返すタスク。</returns>
    async Task<TaskCompletionSource<TimeRecord>> ArrangeFor記録開始の通信中は追加要求を送らず応答後に操作を許可します()
    {
        await Arrange初回一覧(履歴だけの一覧);
        return service.DelayStartResponse();
    }

    /// <summary>記録終了の通信中は追加要求を送らず応答後に操作を許可します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了の通信中は追加要求を送らず応答後に操作を許可します()
    {
        var 応答 = await ArrangeFor記録終了の通信中は追加要求を送らず応答後に操作を許可します();

        var 操作 = tested.ToggleRecordingAsync();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();

        service.StartCount.Should().Be(0);
        service.EndRequests.Should().HaveCount(1);
        応答.SetResult(service.EndedRecord);
        await 操作;
        tested.CanOperate.Should().BeTrue();
    }

    /// <summary>履歴と進行中の記録がある記録中の状態で、終了要求の応答を後から完了できる前提を用意します。</summary>
    /// <returns>進行中の記録を含む一覧の取得後に、終了応答を手動で完了させるための完了源を返すタスク。</returns>
    async Task<TaskCompletionSource<TimeRecord>> ArrangeFor記録終了の通信中は追加要求を送らず応答後に操作を許可します()
    {
        await Arrange初回一覧(進行中の記録を含む一覧);
        return service.DelayEndResponse();
    }

    /// <summary>記録開始の通信失敗では再取得せず確定した一覧を保持し最新状態を未確認にして記録操作を止めます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始の通信失敗では再取得せず確定した一覧を保持し最新状態を未確認にして記録操作を止めます()
    {
        await Arrange開始要求に失敗する初回一覧(new HttpRequestException());

        await tested.ToggleRecordingAsync();

        service.ListCount.Should().Be(1);
        tested.Records.Should().Equal(過去の記録);
        tested.IsStateUnconfirmed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();
        service.StartCount.Should().Be(1);
        service.EndRequests.Should().BeEmpty();
    }

    /// <summary>記録終了の通信失敗では再取得せず確定した一覧を保持し最新状態を未確認にして記録操作を止めます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了の通信失敗では再取得せず確定した一覧を保持し最新状態を未確認にして記録操作を止めます()
    {
        await Arrange終了要求に失敗する初回一覧(new HttpRequestException());

        await tested.ToggleRecordingAsync();

        service.ListCount.Should().Be(1);
        tested.Records.Should().Equal(過去の記録, service.StartedRecord);
        tested.IsStateUnconfirmed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();
        service.StartCount.Should().Be(0);
        service.EndRequests.Should().HaveCount(1);
    }

    /// <summary>選んだプロジェクトの記録の終了に失敗しても、その記録は進行中のまま残ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 選んだプロジェクトの終了に失敗してもその記録は記録中のまま残ります()
    {
        var 調査の進行中記録 = Arrange進行中の記録(調査);
        await ArrangeFor選んだプロジェクトの終了に失敗してもその記録は記録中のまま残ります(調査の進行中記録);

        await tested.ToggleRecordingAsync(調査);

        tested.ActiveRecordFor(調査).Should().Be(調査の進行中記録);
    }

    /// <summary>指定した記録が進行中で、その終了要求が通信失敗となる状態を用意します。</summary>
    /// <param name="record">終了を要求しても進行中のまま保持される対象記録。</param>
    /// <returns>指定の記録が進行中で、終了要求が通信失敗となる状態になった時点で完了するタスク。</returns>
    async Task ArrangeFor選んだプロジェクトの終了に失敗してもその記録は記録中のまま残ります(TimeRecord record)
    {
        await Arrange初回一覧([record]);
        service.EndResponse = Task.FromException<TimeRecord>(new HttpRequestException());
    }

    /// <summary>認証エラーなしに一覧を読み込み記録を開始した場合は再ログインを要求しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証エラーなしに一覧を読み込み記録を開始した場合は再ログインを要求しません()
    {
        tested.IsAuthenticationRequired.Should().BeFalse();

        await Arrange初回一覧(履歴だけの一覧);
        await tested.ToggleRecordingAsync();

        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>初回一覧の認証エラーでは最新状態未確認にせず再ログインが必要になり記録操作を止めます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回一覧の認証エラーでは最新状態未確認にせず再ログインが必要になり記録操作を止めます()
    {
        Arrange初回一覧の失敗(new AuthenticationRequiredException());

        await tested.LoadAsync();
        await tested.ToggleRecordingAsync();

        service.ListCount.Should().Be(1);
        service.StartCount.Should().Be(0);
        service.EndRequests.Should().BeEmpty();
        tested.CanOperate.Should().BeFalse();
        tested.Records.Should().BeEmpty();
        tested.IsAuthenticationRequired.Should().BeTrue();
        tested.IsStateUnconfirmed.Should().BeFalse();
    }

    /// <summary>記録開始の認証エラーでは一覧を保持し最新状態未確認にせず再ログインが必要になり記録操作を止めます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始の認証エラーでは一覧を保持し最新状態未確認にせず再ログインが必要になり記録操作を止めます()
    {
        await Arrange開始要求に失敗する初回一覧(new AuthenticationRequiredException());

        await tested.ToggleRecordingAsync();
        await tested.ToggleRecordingAsync();

        service.ListCount.Should().Be(1);
        service.StartCount.Should().Be(1);
        service.EndRequests.Should().BeEmpty();
        tested.Records.Should().Equal(過去の記録);
        tested.ActiveRecord.Should().BeNull();
        tested.CanOperate.Should().BeFalse();
        tested.IsAuthenticationRequired.Should().BeTrue();
        tested.IsStateUnconfirmed.Should().BeFalse();
    }

    /// <summary>記録終了の認証エラーでは一覧を保持し最新状態未確認にせず再ログインが必要になり記録操作を止めます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了の認証エラーでは一覧を保持し最新状態未確認にせず再ログインが必要になり記録操作を止めます()
    {
        await Arrange終了要求に失敗する初回一覧(new AuthenticationRequiredException());

        await tested.ToggleRecordingAsync();
        await tested.ToggleRecordingAsync();

        service.ListCount.Should().Be(1);
        service.StartCount.Should().Be(0);
        service.EndRequests.Should().Equal(service.StartedRecord);
        tested.Records.Should().Equal(過去の記録, service.StartedRecord);
        tested.ActiveRecord.Should().Be(service.StartedRecord);
        tested.CanOperate.Should().BeFalse();
        tested.IsAuthenticationRequired.Should().BeTrue();
        tested.IsStateUnconfirmed.Should().BeFalse();
    }

    /// <summary>指定のプロジェクトに属する進行中記録を用意します。</summary>
    /// <param name="project">新しい進行中記録の所属先として設定するプロジェクト。</param>
    /// <returns>指定した所属と固定の開始時刻を持ち、新しい識別子が割り当てられた進行中の記録。</returns>
    static TimeRecord Arrange進行中の記録(Project project) => new(Guid.NewGuid(), 開始時刻, null, project);

    /// <summary>初回一覧の取得要求に指定の失敗を返します。</summary>
    /// <param name="error">初回一覧の取得要求に対して返す例外。</param>
    void Arrange初回一覧の失敗(Exception error) =>
        service.ListResponse = Task.FromException<ImmutableArray<TimeRecord>>(error);

    /// <summary>通常の履歴だけを取得済みにし、記録開始要求に指定された失敗を返します。</summary>
    /// <param name="error">記録開始要求に対して返す例外。</param>
    /// <returns>終了済みの履歴だけが取得済みで、開始要求に指定の失敗が返る状態になった時点で完了するタスク。</returns>
    async Task Arrange開始要求に失敗する初回一覧(Exception error)
    {
        await Arrange初回一覧(履歴だけの一覧);
        service.StartResponse = Task.FromException<TimeRecord>(error);
    }

    /// <summary>通常の履歴と進行中の記録を取得済みにし、記録終了要求に指定された失敗を返します。</summary>
    /// <param name="error">記録終了要求に対して返す例外。</param>
    /// <returns>履歴と進行中記録が取得済みで、終了要求に指定の失敗が返る状態になった時点で完了するタスク。</returns>
    async Task Arrange終了要求に失敗する初回一覧(Exception error)
    {
        await Arrange初回一覧(進行中の記録を含む一覧);
        service.EndResponse = Task.FromException<TimeRecord>(error);
    }

    /// <summary>指定の一覧が取得済みで記録操作が可能な状態を用意します。</summary>
    /// <param name="records">初回の一覧取得で返す作業記録群。</param>
    /// <returns>指定した一覧が画面状態に反映され、操作を開始できる時点で完了するタスク。</returns>
    async Task Arrange初回一覧(ImmutableArray<TimeRecord> records)
    {
        service.Records = records;
        await tested.LoadAsync();
    }
}
