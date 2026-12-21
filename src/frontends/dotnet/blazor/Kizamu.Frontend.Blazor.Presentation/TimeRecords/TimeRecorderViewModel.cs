using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録画面の一覧、操作対象、通信状況を管理します。HTMLやHTTPには依存しません。</summary>
/// <param name="service">確定した作業記録を取得する操作境界。</param>
public sealed class TimeRecorderViewModel(ITimeRecordGateway service)
{
    /// <summary>記録操作を受け付けるかと、通信失敗後の案内を決める画面状態です。</summary>
    enum State
    {
        /// <summary>初回の読み込み前または操作中のため、新しい記録操作を受け付けません。</summary>
        Busy,
        /// <summary>確定した一覧を表示し、記録の開始または終了を受け付けます。</summary>
        Ready,
        /// <summary>通信結果を確認できず、直前の一覧を保って操作を停止します。</summary>
        Unconfirmed,
        /// <summary>現在の認証では操作を続行できず、再ログインが必要です。</summary>
        AuthenticationRequired,
    }

    /// <summary>初回の一覧取得が完了してから、次の記録操作を許可します。</summary>
    State state = State.Busy;
    /// <summary>確定した記録を表示順で保持し、終了時は元の位置で応答の記録に差し替えます。</summary>
    List<TimeRecord> records = [];

    /// <summary>取得した順序に、新たに開始した記録を追加した一覧を取得します。</summary>
    public IReadOnlyList<TimeRecord> Records => records;

    /// <summary>指定したプロジェクトに属する記録を取得します。</summary>
    /// <param name="project">対象のプロジェクト。未指定の記録を取得する場合はnull。</param>
    /// <returns>対象の記録。</returns>
    public IReadOnlyList<TimeRecord> RecordsFor(Project? project) =>
        [.. from record in records
            where record.Project?.Id == project?.Id
            select record];

    /// <summary>一覧に含まれる記録中の作業を取得します。</summary>
    public TimeRecord? ActiveRecord => records.FirstOrDefault(it => it.IsRecording);

    /// <summary>指定したプロジェクトに属する記録中の作業を取得します。</summary>
    /// <param name="project">対象のプロジェクト。未指定の記録を取得する場合はnull。</param>
    /// <returns>対象の記録中の作業。該当する記録がなければnull。</returns>
    public TimeRecord? ActiveRecordFor(Project? project) =>
        RecordsFor(project).FirstOrDefault(it => it.IsRecording);

    /// <summary>終了済みの記録について、一覧の終了済みの記録と重なった時間を均等に按分した実質時間を取得します。</summary>
    /// <param name="record">実質時間を取得する、一覧に含まれる記録。</param>
    /// <returns>
    /// プロジェクトを問わず一覧の終了済みの全記録との重なりを按分した時間。
    /// 記録中の記録は按分の対象に含めず、一覧上で記録中の記録を指定した場合はnull。
    /// </returns>
    public TimeSpan? ApportionedDurationFor(TimeRecord record) =>
        CalculateCompletedApportionments()
            .SingleOrDefault(it => it.Record.Id == record.Id)
                ?.Duration;

    /// <summary>指定した記録について、並行数付きの時間帯を時系列で取得します。</summary>
    /// <param name="record">時間帯を取得する、一覧に含まれる記録。</param>
    /// <returns>一覧の終了済みの記録との重なりを按分した時間帯。指定した記録が記録中の場合はnull。</returns>
    /// <exception cref="InvalidOperationException">終了済みの記録を指定し、その ID の終了済み記録が一覧にない場合。</exception>
    public IReadOnlyList<TimeRecordApportionmentPeriod>? ApportionedPeriodsFor(TimeRecord record) =>
        record.IsRecording
            ? null
            : CalculateCompletedApportionments()
                .First(it => it.Record.Id == record.Id).Periods;

    /// <summary>現在の終了済み記録を対象に、重複時間を按分します。</summary>
    /// <returns>終了済み記録ごとの按分結果。</returns>
    IReadOnlyList<TimeRecordApportionmentResult> CalculateCompletedApportionments() =>
        TimeRecordApportionment.Calculate(
            [
                .. from it in records
                   where !it.IsRecording
                   select it
            ]);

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

    /// <summary>対象プロジェクトの記録中の作業を終了するか、なければそのプロジェクトで開始します。</summary>
    /// <param name="project">記録操作の対象となるプロジェクト。</param>
    /// <returns>記録操作と画面状態の更新の完了。</returns>
    public Task ToggleRecordingAsync(Project project)
    {
        if (!CanOperate)
        {
            return Task.CompletedTask;
        }

        return ActiveRecordFor(project) is { } active
            ? RunOperationAsync(() => EndRecordingAsync(active))
            : RunOperationAsync(() => StartRecordingAsync(() => service.StartTimeRecordAsync(project)));
    }

    /// <summary>進行中なら終了結果を一覧の元の位置に反映し、待機中なら新たな開始結果を末尾に加えます。</summary>
    async Task ChangeRecordingAsync()
    {
        if (ActiveRecord is { } active)
        {
            await EndRecordingAsync(active);
        }
        else
        {
            await StartRecordingAsync(service.StartTimeRecordAsync);
        }
    }

    /// <summary>指定した記録を終了し、応答を一覧の元の位置へ反映します。</summary>
    async Task EndRecordingAsync(TimeRecord active)
    {
        var ended = await service.EndTimeRecordAsync(active);
        records[records.FindIndex(it => it.Id == ended.Id)] = ended;
    }

    /// <summary>開始応答を受け取り、確定した記録を一覧の末尾へ加えます。</summary>
    async Task StartRecordingAsync(Func<Task<TimeRecord>> startRecordingAsync)
    {
        records.Add(await startRecordingAsync());
    }

    /// <summary>操作中は次の要求を止め、結果に応じて操作可能、再認証、未確認の各状態に移ります。</summary>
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
