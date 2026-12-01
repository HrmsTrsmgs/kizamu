using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録画面の一覧、操作対象、通信状況を管理します。HTMLやHTTPには依存しません。</summary>
/// <param name="service">確定した作業記録を取得する操作境界。</param>
public sealed class TimeRecorderViewModel(ITimeRecordGateway service)
{
    enum State
    {
        Busy,
        Ready,
        Unconfirmed,
        AuthenticationRequired,
    }

    State state = State.Busy;
    List<TimeRecord> records = [];

    /// <summary>取得した順序に、新たに開始した記録を追加した一覧を取得します。</summary>
    public IReadOnlyList<TimeRecord> Records => records;

    /// <summary>指定したプロジェクトに属する記録を取得します。</summary>
    /// <param name="project">対象のプロジェクト。未指定の記録を取得する場合はnull。</param>
    /// <returns>対象の記録。</returns>
    public IReadOnlyList<TimeRecord> RecordsFor(Project? project) => [.. records.Where(it => it.Project?.Id == project?.Id)];

    /// <summary>一覧に含まれる記録中の作業を取得します。</summary>
    public TimeRecord? ActiveRecord => records.FirstOrDefault(it => it.IsRecording);

    /// <summary>初回一覧の取得が完了し、記録操作を受け付ける状態かどうかを取得します。</summary>
    public bool CanOperate => state == State.Ready;

    /// <summary>通信の失敗により最新の記録の状態を確認できていないかどうかを取得します。</summary>
    public bool IsStateUnconfirmed => state == State.Unconfirmed;

    /// <summary>記録操作を続けるために再ログインが必要かどうかを取得します。</summary>
    public bool IsAuthenticationRequired => state == State.AuthenticationRequired;

    /// <summary>画面の初期化時に作業記録一覧を取得します。</summary>
    /// <returns>読み込みと画面状態の更新の完了。</returns>
    public Task LoadAsync() => RunOperationAsync(async () => records = [.. await service.GetTimeRecordsAsync()]);

    /// <summary>記録中なら終了し、待機中なら開始します。通信中や最新状態が未確認の場合は操作しません。</summary>
    /// <returns>記録操作と画面状態の更新の完了。</returns>
    public Task ToggleRecordingAsync() =>
        CanOperate ? RunOperationAsync(ChangeRecordingAsync) : Task.CompletedTask;

    // 終了した記録は一覧の元の位置で更新し、新規記録は末尾に追加します。
    async Task ChangeRecordingAsync()
    {
        if (ActiveRecord is { } active)
        {
            var ended = await service.EndTimeRecordAsync(active);
            records[records.FindIndex(it => it.Id == ended.Id)] = ended;
        }
        else
        {
            records.Add(await service.StartTimeRecordAsync());
        }
    }

    async Task RunOperationAsync(Func<Task> operation)
    {
        state = State.Busy;
        try
        {
            await operation();
            state = State.Ready;
        }
        catch (AuthenticationRequiredException)
        {
            state = State.AuthenticationRequired;
        }
        catch
        {
            state = State.Unconfirmed;
        }
    }
}
