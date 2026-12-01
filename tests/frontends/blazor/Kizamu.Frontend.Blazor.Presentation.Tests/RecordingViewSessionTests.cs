using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation;
using Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Presentation.Tests;

public sealed class RecordingViewSessionTests
{
    static readonly TimeRecord 記録中の作業 = TimeRecord.Start(DateTimeOffset.Parse("2026-08-01T09:00:00Z"));
    static readonly TimeRecord 終了済みの作業 = 記録中の作業.End(記録中の作業.StartedAt.AddHours(1));
    readonly StubTimeRecordGateway 前の記録サービス = new(記録中の作業, 終了済みの作業);
    readonly RecordingViewSession 新しいセッション =
        new(new StubTimeRecordGateway(記録中の作業, 終了済みの作業), ProjectGatewayMocks.Create());

    [Fact]
    public async Task 前のセッションの初回一覧が後から届いても新しいセッションの記録は変わりません()
    {
        var 応答 = 前の記録サービス.DelayListResponse();
        var 前のセッション = new RecordingViewSession(前の記録サービス, ProjectGatewayMocks.Create());
        var 前の初回取得 = 前のセッション.Recorder.LoadAsync();
        await 新しいセッション.Recorder.LoadAsync();

        応答.SetResult([記録中の作業]);
        await 前の初回取得;

        前のセッション.Recorder.Records.Should().Equal(記録中の作業);
        新しいセッション.Recorder.Records.Should().BeEmpty();
    }

    [Fact]
    public async Task 前のセッションの開始結果が後から届いても新しいセッションの記録は変わりません()
    {
        var 応答 = 前の記録サービス.DelayStartResponse();
        var 前のセッション = new RecordingViewSession(前の記録サービス, ProjectGatewayMocks.Create());
        await 前のセッション.Recorder.LoadAsync();
        var 前の開始操作 = 前のセッション.Recorder.ToggleRecordingAsync();
        await 新しいセッション.Recorder.LoadAsync();

        応答.SetResult(記録中の作業);
        await 前の開始操作;

        前のセッション.Recorder.Records.Should().Equal(記録中の作業);
        新しいセッション.Recorder.Records.Should().BeEmpty();
    }
}
