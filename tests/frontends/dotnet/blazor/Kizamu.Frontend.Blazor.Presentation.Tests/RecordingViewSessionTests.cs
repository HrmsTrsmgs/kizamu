using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation;
using Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Presentation.Tests;

/// <summary>遅れて届いた応答が後からログインした利用者の記録画面を変更しないことを検証します。</summary>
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
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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

    /// <summary>旧セッションが記録開始可能で、開始要求の応答を後から完了できる状態を用意します。</summary>
    /// <returns>前のセッションが記録開始可能な状態になった時点で、開始応答を手動で完了するための完了源を返すタスク。</returns>
    async Task<TaskCompletionSource<TimeRecord>> ArrangeFor前のセッションの開始結果が後から届いても新しいセッションの記録は変わりません()
    {
        var response = 前の記録サービス.DelayStartResponse();
        await 前のセッション.Recorder.LoadAsync();
        return response;
    }
}
