using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Clockify;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.Clockify;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>同じ終了済み記録を同じ送信先へ重ねて送ったときの外部作成回数を検証します。</summary>
public sealed class ClockifyTimeEntrySenderTests
{
    /// <summary>外部作成が成功したときに返す記録IDです。</summary>
    const string Clockify記録ID = "clockify-entry";

    /// <summary>各テストで送信する記録の開始時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);

    /// <summary>各テストで二度送信を操作する終了済み記録です。</summary>
    readonly TimeRecord 終了済み記録 = TimeRecord.Start(開始時刻).End(開始時刻.AddHours(1));

    /// <summary>各テストで二度指定する送信先です。</summary>
    readonly ClockifyDestination 送信先 = new("workspace", "project");

    /// <summary>外部作成の回数と応答のタイミングを確認する通信境界です。</summary>
    readonly Mock<IClockifyTimeEntryClient> client = new(MockBehavior.Strict);

    /// <summary>テストごとの送信操作です。</summary>
    readonly ClockifyTimeEntrySender tested;

    /// <summary>各テストを独立した通信境界と送信操作で準備します。</summary>
    public ClockifyTimeEntrySenderTests() => tested = new(client.Object);

    /// <summary>最初の外部作成の応答前に同じ送信を開始しても、外部作成が一度であることを確かめます。</summary>
    [Fact(Skip = "Clockify送信制御 1。送信中の重複を防ぐ振る舞いを実装するTDDサイクルで解除します。")]
    public async Task 同じ終了済み記録を同じ送信先への送信中に再び送っても外部作成は一度です()
    {
        var (外部作成開始, 作成応答) = ArrangeFor同じ終了済み記録を同じ送信先への送信中に再び送っても外部作成は一度です();
        var 最初の送信 = tested.SendAsync(終了済み記録, 送信先, CancellationToken);
        Task 重ねた送信;
        try
        {
            var 先に完了した処理 = await Task.WhenAny(外部作成開始, 最初の送信).WaitAsync(CancellationToken);
            await 先に完了した処理;
            外部作成開始.IsCompletedSuccessfully.Should().BeTrue();
            重ねた送信 = tested.SendAsync(終了済み記録, 送信先, CancellationToken);
        }
        finally
        {
            作成応答.SetResult(Clockify記録ID);
        }

        await Task.WhenAll(最初の送信, 重ねた送信).WaitAsync(CancellationToken);

        外部作成の呼び出し回数は(Times.Once());
    }

    /// <summary>外部作成の開始を通知し、成功応答をテストから解放できるようにします。</summary>
    /// <returns>外部作成の開始通知と、保留した作成応答。</returns>
    (Task 外部作成開始, TaskCompletionSource<string> 作成応答)
        ArrangeFor同じ終了済み記録を同じ送信先への送信中に再び送っても外部作成は一度です()
    {
        var 外部作成開始 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var 作成応答 = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        Arrange外部作成応答(
            () =>
            {
                外部作成開始.TrySetResult();
                return 作成応答.Task;
            });
        return (外部作成開始.Task, 作成応答);
    }

    /// <summary>同じ送信先への作成が一度成功した後に同じ記録を送っても、外部作成が一度であることを確かめます。</summary>
    [Fact(Skip = "Clockify送信制御 2。送信成功後の重複を防ぐ振る舞いを実装するTDDサイクルで解除します。")]
    public async Task 同じ終了済み記録を同じ送信先への送信成功後に再び送っても外部作成は一度です()
    {
        ArrangeFor同じ終了済み記録を同じ送信先への送信成功後に再び送っても外部作成は一度です();

        await tested.SendAsync(終了済み記録, 送信先, CancellationToken);
        外部作成の呼び出し回数は(Times.Once());

        await tested.SendAsync(終了済み記録, 送信先, CancellationToken);

        外部作成の呼び出し回数は(Times.Once());
    }

    /// <summary>外部作成が成功するように準備します。</summary>
    void ArrangeFor同じ終了済み記録を同じ送信先への送信成功後に再び送っても外部作成は一度です() =>
        Arrange外部作成応答(() => Task.FromResult(Clockify記録ID));

    /// <summary>Clockifyの記録作成が呼ばれた回数を検証します。</summary>
    /// <param name="times">期待する呼び出し回数。</param>
    void 外部作成の呼び出し回数は(Times times) =>
        client.Verify(it => it.CreateTimeEntryAsync(
            It.IsAny<ClockifyDestination>(),
            It.IsAny<(DateTimeOffset, DateTimeOffset)>(),
            It.IsAny<CancellationToken>()), times);

    /// <summary>Clockifyの記録作成に対する応答を設定します。</summary>
    /// <param name="応答">各呼び出しに対する作成応答を返す処理。</param>
    void Arrange外部作成応答(Func<Task<string>> 応答) =>
        client.Setup(it => it.CreateTimeEntryAsync(
            It.IsAny<ClockifyDestination>(),
            It.IsAny<(DateTimeOffset, DateTimeOffset)>(),
            It.IsAny<CancellationToken>())).Returns(応答);
}
