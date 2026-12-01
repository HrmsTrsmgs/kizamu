using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

public sealed class TimeRecorderViewModelTests
{
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    static readonly DateTimeOffset 終了時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
    readonly TimeRecord 過去の記録 = TimeRecord.Start(開始時刻.AddHours(-2)).End(開始時刻.AddHours(-1));
    readonly StubTimeRecordGateway service = new(new(記録ID, 開始時刻, null), new(記録ID, 開始時刻, 終了時刻));
    readonly TimeRecorderViewModel tested;

    public TimeRecorderViewModelTests()
    {
        tested = new(service);
    }

    /// <summary>プロジェクトの名前ではなく識別子で記録の所属を照合します。</summary>
    [Fact]
    public async Task 選んだプロジェクトと同じ識別子を持つ所属の記録だけを取得できます()
    {
        var 対象 = new TimeRecord(Guid.NewGuid(), 開始時刻, 終了時刻, new Project("開発", "development"));
        var 別のプロジェクトの記録 = new TimeRecord(Guid.NewGuid(), 開始時刻, 終了時刻, new Project("調査", "research"));
        await 初回一覧を読み込む([過去の記録, 対象, 別のプロジェクトの記録]);

        tested.RecordsFor(new Project("別の名前", "development")).Should().Equal(対象);
    }

    [Fact]
    public async Task 未指定を選ぶと所属のない記録だけを取得できます()
    {
        var 所属付きの記録 = new TimeRecord(Guid.NewGuid(), 開始時刻, 終了時刻, new Project("開発", "development"));
        await 初回一覧を読み込む([所属付きの記録, 過去の記録]);

        tested.RecordsFor(null).Should().Equal(過去の記録);
    }

    [Fact]
    public async Task 初回一覧を取得する前は記録の開始を要求できません()
    {
        await tested.ToggleRecordingAsync();

        service.StartCount.Should().Be(0);
        tested.CanOperate.Should().BeFalse();
    }

    [Fact]
    public async Task 初回一覧の応答を待つ間は記録を開始できず取得後に開始できます()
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

    [Fact]
    public async Task 初回一覧の取得に失敗すると最新状態が未確認になり開始を要求できません()
    {
        service.ListResponse = Task.FromException<ImmutableArray<TimeRecord>>(new HttpRequestException());

        await tested.LoadAsync();

        tested.IsStateUnconfirmed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();
        service.StartCount.Should().Be(0);
    }

    [Fact]
    public async Task 初回取得した記録は応答順で一覧に並びます()
    {
        service.Records = [過去の記録, service.StartedRecord];

        await tested.LoadAsync();

        tested.Records.Should().Equal(過去の記録, service.StartedRecord);
    }

    [Fact]
    public async Task 初回一覧に記録中の作業があると操作欄にその記録を表示します()
    {
        await 初回一覧を読み込む([過去の記録, service.StartedRecord]);

        tested.ActiveRecord.Should().Be(service.StartedRecord);
        tested.CanOperate.Should().BeTrue();
    }

    [Fact]
    public async Task 記録を開始すると確定した記録を一覧の末尾と操作欄に反映します()
    {
        await 初回一覧を読み込む([過去の記録]);

        await tested.ToggleRecordingAsync();

        service.StartCount.Should().Be(1);
        tested.Records.Should().Equal(過去の記録, service.StartedRecord);
        tested.ActiveRecord.Should().Be(service.StartedRecord);
    }

    [Fact]
    public async Task 初回一覧で記録中だった記録を終了すると元の位置で更新し他の履歴は残ります()
    {
        var 後の履歴 = TimeRecord.Start(開始時刻.AddMinutes(10)).End(開始時刻.AddMinutes(20));
        service.Records = [過去の記録, service.StartedRecord, 後の履歴];
        await tested.LoadAsync();

        await tested.ToggleRecordingAsync();

        service.EndRequests.Should().Equal(service.StartedRecord);
        tested.Records.Should().Equal(過去の記録, service.EndedRecord, 後の履歴);
    }

    [Fact]
    public async Task この画面で開始した記録を終了すると操作欄は待機中になり次の記録を開始できます()
    {
        await 初回一覧を読み込む([過去の記録]);
        await tested.ToggleRecordingAsync();

        await tested.ToggleRecordingAsync();

        service.EndRequests.Should().Equal(service.StartedRecord);
        tested.ActiveRecord.Should().BeNull();

        service.StartedRecord = TimeRecord.Start(終了時刻);
        await tested.ToggleRecordingAsync();

        tested.Records.Should().Equal(過去の記録, service.EndedRecord, service.StartedRecord);
        tested.ActiveRecord.Should().Be(service.StartedRecord);
    }

    [Fact]
    public async Task 記録開始の通信中は追加要求を送らず応答後に操作を許可します()
    {
        await 初回一覧を読み込む([過去の記録]);
        var 応答 = service.DelayStartResponse();

        var 操作 = tested.ToggleRecordingAsync();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();

        service.StartCount.Should().Be(1);
        service.EndRequests.Should().BeEmpty();
        応答.SetResult(service.StartedRecord);
        await 操作;
        tested.CanOperate.Should().BeTrue();
    }

    [Fact]
    public async Task 記録終了の通信中は追加要求を送らず応答後に操作を許可します()
    {
        await 初回一覧を読み込む([過去の記録, service.StartedRecord]);
        var 応答 = service.DelayEndResponse();

        var 操作 = tested.ToggleRecordingAsync();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();

        service.StartCount.Should().Be(0);
        service.EndRequests.Should().HaveCount(1);
        応答.SetResult(service.EndedRecord);
        await 操作;
        tested.CanOperate.Should().BeTrue();
    }

    [Fact]
    public async Task 記録開始に失敗すると再取得せず確定した一覧を保持して記録操作を止めます()
    {
        await 初回一覧を読み込む([過去の記録]);
        service.StartResponse = Task.FromException<TimeRecord>(new HttpRequestException());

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

    [Fact]
    public async Task 記録終了に失敗すると再取得せず確定した一覧を保持して記録操作を止めます()
    {
        await 初回一覧を読み込む([過去の記録, service.StartedRecord]);
        service.EndResponse = Task.FromException<TimeRecord>(new HttpRequestException());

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

    [Fact]
    public async Task 認証エラーを受け取る前は再ログインが必要な状態ではありません()
    {
        tested.IsAuthenticationRequired.Should().BeFalse();

        await 初回一覧を読み込む([過去の記録]);
        await tested.ToggleRecordingAsync();

        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    [Fact]
    public async Task 初回一覧で認証エラーを受け取ると再ログインが必要になり記録操作を止めます()
    {
        service.ListResponse = Task.FromException<ImmutableArray<TimeRecord>>(new AuthenticationRequiredException());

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

    [Fact]
    public async Task 記録開始で認証エラーを受け取ると一覧を保持して再ログインが必要になり記録操作を止めます()
    {
        await 初回一覧を読み込む([過去の記録]);
        service.StartResponse = Task.FromException<TimeRecord>(new AuthenticationRequiredException());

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

    [Fact]
    public async Task 記録終了で認証エラーを受け取ると一覧を保持して再ログインが必要になり記録操作を止めます()
    {
        await 初回一覧を読み込む([過去の記録, service.StartedRecord]);
        service.EndResponse = Task.FromException<TimeRecord>(new AuthenticationRequiredException());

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

    async Task 初回一覧を読み込む(ImmutableArray<TimeRecord> records)
    {
        service.Records = records;
        await tested.LoadAsync();
    }
}
