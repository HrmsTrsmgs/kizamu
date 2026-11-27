using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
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
        await 初回一覧を読み込む(記録中: true);

        tested.ActiveRecord.Should().Be(service.StartedRecord);
        tested.CanOperate.Should().BeTrue();
    }

    [Fact]
    public async Task 記録を開始すると確定した記録を一覧の末尾と操作欄に反映します()
    {
        await 初回一覧を読み込む(記録中: false);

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
        await 初回一覧を読み込む(記録中: false);
        await tested.ToggleRecordingAsync();

        await tested.ToggleRecordingAsync();

        service.EndRequests.Should().Equal(service.StartedRecord);
        tested.ActiveRecord.Should().BeNull();

        service.StartedRecord = TimeRecord.Start(終了時刻);
        await tested.ToggleRecordingAsync();

        tested.Records.Should().Equal(過去の記録, service.EndedRecord, service.StartedRecord);
        tested.ActiveRecord.Should().Be(service.StartedRecord);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task 記録操作の通信中は追加の要求を送らず応答後に操作を許可します(bool 終了操作)
    {
        await 初回一覧を読み込む(記録中: 終了操作);
        var 応答 = 終了操作 ? service.DelayEndResponse() : service.DelayStartResponse();

        var 操作 = tested.ToggleRecordingAsync();
        tested.CanOperate.Should().BeFalse();
        await tested.ToggleRecordingAsync();

        記録操作の要求回数を確認する(終了操作, 1);
        応答.SetResult(終了操作 ? service.EndedRecord : service.StartedRecord);
        await 操作;
        tested.CanOperate.Should().BeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task 記録操作に失敗すると再取得せず確定した一覧を保持して記録操作を止めます(bool 終了操作)
    {
        await 初回一覧を読み込む(記録中: 終了操作);
        var 確定した一覧 = service.Records;
        記録操作を失敗させる(終了操作);

        await tested.ToggleRecordingAsync();

        service.ListCount.Should().Be(1);
        tested.Records.Should().Equal(確定した一覧);
        tested.IsStateUnconfirmed.Should().BeTrue();
        tested.CanOperate.Should().BeFalse();

        await tested.ToggleRecordingAsync();
        記録操作の要求回数を確認する(終了操作, 1);
    }

    async Task 初回一覧を読み込む(bool 記録中)
    {
        service.Records = 記録中 ? [過去の記録, service.StartedRecord] : [過去の記録];
        await tested.LoadAsync();
    }

    void 記録操作を失敗させる(bool 終了操作)
    {
        var 応答 = Task.FromException<TimeRecord>(new HttpRequestException());
        if (終了操作)
            service.EndResponse = 応答;
        else
            service.StartResponse = 応答;
    }

    void 記録操作の要求回数を確認する(bool 終了操作, int 回数)
    {
        service.StartCount.Should().Be(終了操作 ? 0 : 回数);
        service.EndRequests.Should().HaveCount(終了操作 ? 回数 : 0);
    }
}
