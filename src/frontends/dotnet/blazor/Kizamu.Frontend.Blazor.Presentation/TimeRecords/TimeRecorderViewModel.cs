using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録画面の一覧、操作対象、通信状況を管理します。HTMLやHTTPには依存しません。</summary>
/// <param name="service">利用者の記録の取得、開始、終了、削除、復元を行う操作境界。</param>
public sealed class TimeRecorderViewModel(ITimeRecordGateway service)
{
    /// <summary>記録操作を受け付けるかと、通信失敗後の案内を決める画面状態です。</summary>
    enum State
    {
        /// <summary>初回の読み込み前または操作中のため、新しい記録操作を受け付けません。</summary>
        Busy,
        /// <summary>確定した一覧を表示し、記録の開始、終了、削除、復元を受け付けます。</summary>
        Ready,
        /// <summary>通信結果を確認できず、直前の一覧を保って操作を停止します。</summary>
        Unconfirmed,
        /// <summary>現在の認証では操作を続行できず、再ログインが必要です。</summary>
        AuthenticationRequired,
    }

    /// <summary>初回一覧を取得する前や操作中、操作可能、通信失敗と認証切れを区別する現在の状態です。</summary>
    State state = State.Busy;
    /// <summary>確定した作業記録を表示順で保持する一覧です。</summary>
    List<TimeRecord> records = [];
    /// <summary>元に戻す対象の記録と、削除されたときの一覧内の位置です。元に戻す対象がなければnullです。</summary>
    (TimeRecord Record, int Index)? restorable;

    /// <summary>取得した記録と、この画面で新たに開始した記録の一覧を取得します。</summary>
    public IReadOnlyList<TimeRecord> Records => records;

    /// <summary>指定したプロジェクトと同じ所属識別子を持つ記録を取得します。</summary>
    /// <param name="project">対象のプロジェクト。nullまたは識別子が未設定のプロジェクトの場合は、所属識別子がない記録を対象にします。</param>
    /// <returns>一覧の順序を保った対象の記録。</returns>
    public IReadOnlyList<TimeRecord> RecordsFor(Project? project) =>
        [.. from record in records
            where record.Project?.Id == project?.Id
            select record];

    /// <summary>一覧で最初に見つかった記録中の作業を取得します。記録中の作業がなければnullです。</summary>
    public TimeRecord? ActiveRecord => records.FirstOrDefault(it => it.IsRecording);

    /// <summary>指定したプロジェクトと同じ所属識別子の記録中の作業を取得します。</summary>
    /// <param name="project">対象のプロジェクト。nullまたは識別子が未設定のプロジェクトの場合は、所属識別子がない記録を対象にします。</param>
    /// <returns>一覧で最初の該当する記録中の作業。該当する記録がなければnull。</returns>
    public TimeRecord? ActiveRecordFor(Project? project) =>
        RecordsFor(project).FirstOrDefault(it => it.IsRecording);

    /// <summary>記録パネルに表示する進行中の作業と、開始または終了の操作可否を取得します。</summary>
    /// <param name="project">選択中のプロジェクト。未指定の場合はnull。</param>
    /// <returns>未指定なら一覧全体、指定時はそのプロジェクトの進行中の作業と、操作を受け付けるかどうか。</returns>
    public (TimeRecord? ActiveRecord, bool CanOperate) PanelStateFor(Project? project)
    {
        if (project is null) return (ActiveRecord, CanOperate);

        var active = ActiveRecordFor(project);
        return (active, CanOperate);
    }

    /// <summary>操作時点のパネルの状態を確認し、選択したプロジェクトの記録を終了します。終了が確定すると元に戻す対象をなくします。</summary>
    /// <param name="project">終了対象のプロジェクト。</param>
    /// <returns>記録の終了と状態更新の完了。操作できない場合は何もせず完了します。</returns>
    internal Task EndProjectRecordingAsync(Project project) =>
        PanelStateFor(project) is { CanOperate: true, ActiveRecord: { } active }
            ? RunOperationAsync(() => EndRecordingAsync(active))
            : Task.CompletedTask;

    /// <summary>初回一覧の取得が完了し、記録操作を受け付ける状態かどうかを取得します。</summary>
    public bool CanOperate => state == State.Ready;

    /// <summary>通信の失敗により最新の記録の状態を確認できていないかどうかを取得します。</summary>
    public bool IsStateUnconfirmed => state == State.Unconfirmed;

    /// <summary>記録操作を続けるために再ログインが必要かどうかを取得します。</summary>
    public bool IsAuthenticationRequired => state == State.AuthenticationRequired;

    /// <summary>作業記録一覧を取得して画面の状態に反映します。</summary>
    /// <returns>読み込みと画面状態の更新の完了。</returns>
    public Task LoadAsync() => RunOperationAsync(async () => records = [.. await service.GetTimeRecordsAsync()]);

    /// <summary>記録中なら終了し、待機中なら開始します。開始または終了が確定すると元に戻す対象をなくします。操作できない状態では何もせず完了します。</summary>
    /// <returns>記録操作と画面状態の更新の完了。</returns>
    public Task ToggleRecordingAsync() =>
        CanOperate ? RunOperationAsync(ChangeRecordingAsync) : Task.CompletedTask;

    /// <summary>対象プロジェクトの記録中の作業を終了するか、なければそのプロジェクトで開始します。開始または終了が確定すると元に戻す対象をなくします。操作できない状態では何もせず完了します。</summary>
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

    /// <summary>元に戻せる、直近に削除した記録を取得します。削除が確定していなければ、また元に戻した後や記録を開始・終了した後はnullです。</summary>
    public TimeRecord? RestorableRecord => restorable?.Record;

    /// <summary>操作できる状態では指定した記録の削除を要求し、応答を受けた後に一覧から取り除きます。削除が確定すると、その記録を元に戻す対象として示します。操作できない状態では何もせず完了します。</summary>
    /// <param name="record">一覧で保持している削除対象の作業記録。</param>
    /// <returns>削除の結果を一覧と画面状態に反映した時点、または操作できない状態で何もせず完了した時点で完了するタスク。</returns>
    /// <remarks>削除の失敗は例外として伝えず、一覧を残して最新状態を未確認にします。認証切れは再ログインが必要な状態にします。</remarks>
    public Task DeleteRecordAsync(TimeRecord record) =>
        CanOperate ? RunOperationAsync(() => DeleteAsync(record)) : Task.CompletedTask;

    /// <summary>削除の応答を受けてから一覧から取り除き、その記録を元に戻す対象として示します。</summary>
    /// <param name="record">一覧で保持している削除対象の作業記録。</param>
    /// <returns>削除が確定して一覧と元に戻す対象を更新した時点で完了するタスク。</returns>
    /// <remarks>削除の失敗は呼び出し元へ伝えます。一覧と元に戻す対象は変えません。</remarks>
    /// <exception cref="AuthenticationRequiredException">現在の認証情報が受理されず、再ログインが必要な場合。</exception>
    async Task DeleteAsync(TimeRecord record)
    {
        await service.DeleteTimeRecordAsync(record);
        var index = records.FindIndex(it => it.Id == record.Id);
        records.RemoveAll(it => it.Id == record.Id);
        restorable = (record, index);
    }

    /// <summary>操作できる状態で元に戻す対象があれば、復元を要求し、応答後に削除前の位置へ戻して元に戻す対象をなくします。操作できない状態や対象がなければ何もせず完了します。</summary>
    /// <returns>復元の結果を一覧と画面状態に反映した時点、または要求せず何もせず完了した時点で完了するタスク。</returns>
    /// <remarks>復元の失敗は呼び出し元へ伝えず、一覧と元に戻す対象を残して最新状態を未確認にします。認証切れは再ログインが必要な状態にします。</remarks>
    public Task RestoreDeletedRecordAsync() =>
        CanOperate && restorable is { } target
            ? RunOperationAsync(() => RestoreAsync(target))
            : Task.CompletedTask;

    /// <summary>復元の応答を受けてから、削除前の位置へ記録を戻し、元に戻す対象をなくします。</summary>
    /// <param name="target">元に戻す対象の記録と、削除時の一覧内の位置。</param>
    /// <returns>復元が確定して一覧に戻し、元に戻す対象をなくした時点で完了するタスク。</returns>
    /// <remarks>復元の失敗は呼び出し元へ伝えます。一覧と元に戻す対象は変えません。</remarks>
    /// <exception cref="AuthenticationRequiredException">現在の認証情報が受理されず、再ログインが必要な場合。</exception>
    async Task RestoreAsync((TimeRecord Record, int Index) target)
    {
        await service.RestoreTimeRecordAsync(target.Record);
        records.Insert(target.Index, target.Record);
        restorable = null;
    }

    /// <summary>進行中なら終了結果を一覧の元の位置に反映し、待機中なら新たな開始結果を末尾に加えます。開始または終了が確定すると元に戻す対象をなくします。</summary>
    /// <returns>開始または終了の応答が一覧に反映された時点で完了するタスク。</returns>
    /// <remarks>開始・終了の失敗はここでは状態へ変換せず、呼び出し元へ伝えます。</remarks>
    /// <exception cref="AuthenticationRequiredException">現在の認証情報が受理されず、再ログインが必要な場合。</exception>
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

    /// <summary>指定した記録を終了し、応答を一覧の元の位置へ反映して、元に戻す対象をなくします。</summary>
    /// <param name="active">一覧で保持している終了対象の作業記録。</param>
    /// <returns>確定した終了結果が一覧に反映され、元に戻す対象をなくした時点で完了するタスク。</returns>
    /// <remarks>終了応答と同じ識別子を持つ記録が一覧に存在する必要があります。操作の失敗は呼び出し元へ伝え、元に戻す対象は残します。</remarks>
    /// <exception cref="AuthenticationRequiredException">現在の認証情報が受理されず、再ログインが必要な場合。</exception>
    async Task EndRecordingAsync(TimeRecord active)
    {
        var ended = await service.EndTimeRecordAsync(active);
        records[records.FindIndex(it => it.Id == ended.Id)] = ended;
        restorable = null;
    }

    /// <summary>開始応答を受け取り、確定した記録を一覧の末尾へ加えて、元に戻す対象をなくします。</summary>
    /// <param name="startRecordingAsync">記録先（未指定を含む）で開始を要求し、確定した作業記録を取得する処理。</param>
    /// <returns>開始結果が一覧に追加された時点で完了するタスク。</returns>
    /// <remarks>開始要求の失敗はそのまま呼び出し元へ伝えます。</remarks>
    /// <exception cref="AuthenticationRequiredException">現在の認証情報が受理されず、再ログインが必要な場合。</exception>
    async Task StartRecordingAsync(Func<Task<TimeRecord>> startRecordingAsync)
    {
        records.Add(await startRecordingAsync());
        restorable = null;
    }

    /// <summary>操作中は次の要求を止め、結果に応じて操作可能、再認証、未確認の各状態に移ります。</summary>
    /// <param name="operation">一覧取得または記録操作を行い、応答を一覧に反映する処理。</param>
    /// <returns>操作の結果または例外に応じて画面状態を更新した時点で完了するタスク。</returns>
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
