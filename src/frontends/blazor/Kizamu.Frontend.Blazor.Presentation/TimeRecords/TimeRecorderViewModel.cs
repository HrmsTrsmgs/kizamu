using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録画面の一覧、操作対象、直近の操作結果を管理します。HTMLやHTTPには依存しません。</summary>
/// <param name="service">確定した作業記録を取得する操作境界。</param>
public sealed class TimeRecorderViewModel(ITimeRecordGateway service) : ITimeRecorderViewModel
{
    readonly TimeRecordListViewModel recordList = new();
    readonly TimeRecordEndTargetTracker endTargets = new();
    readonly TimeRecordLoadTracker loadTracker = new();
    readonly TimeRecorderOperationViewModel operationStatus = new();
    Project? selectedProject;

    /// <summary>取得した順序に、新たに開始した記録を追加した一覧を取得します。</summary>
    public IReadOnlyList<TimeRecord> Records => recordList.Records;

    /// <summary>終了操作の対象となる記録があるかどうかを取得します。</summary>
    public bool IsRecording => RecordToEnd is not null;

    TimeRecord? RecordToEnd => endTargets.FindEndTarget(selectedProject, Records);

    /// <summary>記録操作または状態確認の通信中かどうかを取得します。</summary>
    public bool IsBusy => operationStatus.IsBusy;

    /// <summary>操作失敗後の最新状態を確認できていないかどうかを取得します。</summary>
    public bool IsStateUnconfirmed => operationStatus.IsStateUnconfirmed;

    /// <inheritdoc />
    public bool CanOperate => operationStatus.CanOperate;

    /// <inheritdoc />
    public bool CanReload => operationStatus.CanReload;

    /// <summary>利用者の操作で失敗が発生したかどうかを取得します。</summary>
    public bool HasOperationFailed => operationStatus.HasOperationFailed;

    /// <inheritdoc />
    public TimeRecorderViewNotice Notice => operationStatus.Notice;

    /// <inheritdoc />
    public Task ToggleRecordingAsync() =>
        RunUserOperationAsync(IsRecording ? EndTimeRecordAsync : StartTimeRecordAsync);

    /// <inheritdoc />
    public Task ReloadRecordsAsync() =>
        CanReload ? RunUserOperationAsync(LoadAsync) : Task.CompletedTask;

    async Task RunUserOperationAsync(Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch
        {
            operationStatus.MarkOperationFailed();
        }
    }

    /// <summary>操作した直近の記録を取得します。終了後も結果を残し、再開始時に差し替えます。</summary>
    public TimeRecord? DisplayedRecord { get; private set; }

    /// <summary>記録操作の対象プロジェクトを選択します。nullはプロジェクト未指定を表します。</summary>
    /// <param name="project">対象プロジェクト。未指定の場合はnull。</param>
    public void SelectProject(Project? project) => selectedProject = project;

    /// <summary>取得した一覧と取得中に確定した操作で表示と終了対象を更新します。</summary>
    /// <returns>読み込みと画面状態の更新の完了。</returns>
    public async Task LoadAsync()
    {
        var isRecovery = IsStateUnconfirmed;
        if (isRecovery)
        {
            if (IsBusy) return;
            operationStatus.BeginOperation();
        }
        using var load = loadTracker.Begin();
        try
        {
            var loadedRecords = await service.GetTimeRecordsAsync();
            if (!load.IsCurrent) return;
            ApplyLoadedRecords(loadedRecords, load.Updates);
            operationStatus.ConfirmRecords();
        }
        finally
        {
            if (isRecovery) operationStatus.CompleteOperation();
        }
    }

    /// <summary>操作の成否を一覧で確認し、再取得できなければ未確認状態として操作を止めます。</summary>
    async Task ReloadAfterOperationFailureAsync()
    {
        loadTracker.Invalidate();
        try
        {
            await LoadAsync();
        }
        catch
        {
            operationStatus.MarkRecordsUnconfirmed();
            throw;
        }
    }

    /// <summary>未記録の対象で記録を開始し、一覧と操作欄へ確定した結果を反映します。既に記録中の場合は何もしません。</summary>
    /// <returns>開始と画面状態の更新の完了。</returns>
    public Task StartTimeRecordAsync()
    {
        if (!CanOperate || IsRecording) return Task.CompletedTask;
        var project = selectedProject;
        return RunRecordOperationAsync(
            service.StartTimeRecordAsync,
            record => ApplyStartedRecord(project, record));
    }

    /// <summary>操作対象の記録を終了し、一覧と、表示中であれば操作欄を更新します。対象がなければ何もしません。</summary>
    /// <returns>終了と画面状態の更新の完了。</returns>
    public Task EndTimeRecordAsync()
    {
        if (!CanOperate || RecordToEnd is not { } recordToEnd) return Task.CompletedTask;
        var project = selectedProject;
        return RunRecordOperationAsync(
            () => service.EndTimeRecordAsync(recordToEnd),
            record => ApplyEndedRecord(project, record));
    }

    /// <summary>取得した記録を一覧、操作欄、終了対象へ反映します。</summary>
    void ApplyLoadedRecords(IReadOnlyList<TimeRecord> loadedRecords, IReadOnlyList<TimeRecord> updatesDuringLoad)
    {
        recordList.ApplyLoadedRecords(loadedRecords, updatesDuringLoad);
        DisplayedRecord = Records.FirstOrDefault(record => record.Id == DisplayedRecord?.Id) ?? DisplayedRecord;
        endTargets.Reconcile(selectedProject, Records, updatesDuringLoad);
    }

    /// <summary>確定した開始記録を画面の一覧と操作欄、開始元の終了対象へ反映します。</summary>
    void ApplyStartedRecord(Project? project, TimeRecord record)
    {
        recordList.ApplyStartedRecord(record);
        DisplayedRecord = record;
        endTargets.Assign(project, record);
    }

    /// <summary>確定した終了記録を一覧と表示中の操作欄に反映し、終了元の割り当てを解除します。</summary>
    void ApplyEndedRecord(Project? project, TimeRecord record)
    {
        recordList.ApplyEndedRecord(record);
        if (DisplayedRecord is not null)
        {
            DisplayedRecord = record;
        }
        endTargets.Unassign(project);
    }

    /// <summary>要求から状態反映まで二重操作を防ぎ、失敗した場合は一覧で結果を確認します。</summary>
    async Task RunRecordOperationAsync(Func<Task<TimeRecord>> request, Action<TimeRecord> applyRecord)
    {
        operationStatus.BeginOperation();
        try
        {
            var record = await request();
            applyRecord(record);
            loadTracker.RecordUpdate(record);
        }
        catch
        {
            await ReloadAfterOperationFailureAsync();
            throw;
        }
        finally
        {
            operationStatus.CompleteOperation();
        }
    }
}
