using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

/// <summary>作業記録ViewModelのテストで応答を切り替え、一覧取得の回数と開始・終了・削除・復元の要求対象を記録します。</summary>
/// <param name="startedRecord">開始操作で返す記録。</param>
/// <param name="endedRecord">終了操作で返す記録。</param>
sealed class StubTimeRecordGateway(
    TimeRecord startedRecord,
    TimeRecord endedRecord)
    : ITimeRecordGateway
{
    /// <summary>一覧取得で返す応答です。未設定の場合は <see cref="Records"/> を返します。</summary>
    public Task<ImmutableArray<TimeRecord>>? ListResponse { get; set; }
    /// <summary>一覧の応答を個別に指定していない場合に返す記録です。</summary>
    public ImmutableArray<TimeRecord> Records { get; set; } = [];
    /// <summary>開始の応答を個別に指定していない場合に返す記録です。</summary>
    public TimeRecord StartedRecord { get; set; } = startedRecord;
    /// <summary>開始操作で返す応答です。未設定の場合は <see cref="StartedRecord"/> を返します。</summary>
    public Task<TimeRecord>? StartResponse { get; set; }
    /// <summary>終了操作で返す応答です。未設定の場合は <see cref="EndedRecord"/> を返します。</summary>
    public Task<TimeRecord>? EndResponse { get; set; }
    /// <summary>プロジェクト未指定を含む、開始要求の受信順のプロジェクト一覧です。</summary>
    readonly List<Project?> startProjectRequests = [];
    /// <summary>開始操作を要求された回数です。</summary>
    public int StartCount => startProjectRequests.Count;
    /// <summary>開始を要求されたプロジェクトの履歴を要求順に取得します。未指定の要求はnullです。</summary>
    public IReadOnlyList<Project?> StartProjectRequests => field ??= startProjectRequests.AsReadOnly();
    /// <summary>一覧取得を要求された回数です。</summary>
    public int ListCount { get; private set; }
    /// <summary>終了の応答を個別に指定していない場合に返す記録です。</summary>
    public TimeRecord EndedRecord { get; } = endedRecord;
    /// <summary>終了を要求された記録を、要求順に保持します。</summary>
    public List<TimeRecord> EndRequests { get; } = [];
    /// <summary>削除操作で返す応答です。既定では成功します。</summary>
    public Task DeleteResponse { get; set; } = Task.CompletedTask;
    /// <summary>削除を要求された記録を、要求順に保持します。</summary>
    public List<TimeRecord> DeleteRequests { get; } = [];
    /// <summary>復元操作で返す応答です。既定では成功します。</summary>
    public Task RestoreResponse { get; set; } = Task.CompletedTask;
    /// <summary>復元を要求された記録を、要求順に保持します。</summary>
    public List<TimeRecord> RestoreRequests { get; } = [];

    /// <summary>一覧の応答を、呼び出し側が完了させるまで保留します。</summary>
    /// <returns>記録一覧の保留中の応答を成功または失敗で完了できる完了源。</returns>
    public TaskCompletionSource<ImmutableArray<TimeRecord>> DelayListResponse()
    {
        var response = new TaskCompletionSource<ImmutableArray<TimeRecord>>();
        ListResponse = response.Task;
        return response;
    }

    /// <summary>開始の応答を、呼び出し側が成功または失敗を返すまで保留します。</summary>
    /// <returns>記録開始の保留中の応答を成功または失敗で完了できる完了源。</returns>
    public TaskCompletionSource<TimeRecord> DelayStartResponse()
    {
        var response = new TaskCompletionSource<TimeRecord>();
        StartResponse = response.Task;
        return response;
    }

    /// <summary>終了の応答を、呼び出し側が成功または失敗を返すまで保留します。</summary>
    /// <returns>記録終了の保留中の応答を成功または失敗で完了できる完了源。</returns>
    public TaskCompletionSource<TimeRecord> DelayEndResponse()
    {
        var response = new TaskCompletionSource<TimeRecord>();
        EndResponse = response.Task;
        return response;
    }

    /// <summary>削除の応答を、呼び出し側が成功または失敗を返すまで保留します。</summary>
    /// <returns>記録削除の保留中の応答を成功または失敗で完了できる完了源。</returns>
    public TaskCompletionSource DelayDeleteResponse()
    {
        var response = new TaskCompletionSource();
        DeleteResponse = response.Task;
        return response;
    }

    /// <summary>復元の応答を、呼び出し側が成功または失敗を返すまで保留します。</summary>
    /// <returns>記録復元の保留中の応答を成功または失敗で完了できる完了源。</returns>
    public TaskCompletionSource DelayRestoreResponse()
    {
        var response = new TaskCompletionSource();
        RestoreResponse = response.Task;
        return response;
    }

    /// <summary>一覧取得の回数を記録し、設定された応答を返します。</summary>
    /// <returns>事前に指定した一覧応答。未指定なら通常の記録一覧を返す完了済みタスク。</returns>
    public Task<ImmutableArray<TimeRecord>> GetTimeRecordsAsync()
    {
        ListCount++;
        return ListResponse ?? Task.FromResult(Records);
    }

    /// <summary>プロジェクト未指定の開始要求を記録し、設定された応答を返します。</summary>
    /// <returns>プロジェクト未指定の開始要求に設定してある記録応答のタスク。</returns>
    public Task<TimeRecord> StartTimeRecordAsync() => StartTimeRecordAsync(null);

    /// <summary>開始を要求されたプロジェクトを保持し、設定された応答を返します。</summary>
    /// <param name="project">記録を開始するプロジェクト。未指定のときは <see langword="null"/>。</param>
    /// <returns>指定した開始応答。未指定なら通常の開始済み記録を返す完了済みタスク。</returns>
    public Task<TimeRecord> StartTimeRecordAsync(Project? project)
    {
        startProjectRequests.Add(project);
        return StartResponse ?? Task.FromResult(StartedRecord);
    }

    /// <summary>終了を要求された記録を保持し、設定された応答を返します。</summary>
    /// <param name="record">終了を要求する記録。</param>
    /// <returns>指定した終了応答。未指定なら通常の終了済み記録を返す完了済みタスク。</returns>
    public Task<TimeRecord> EndTimeRecordAsync(TimeRecord record)
    {
        EndRequests.Add(record);
        return EndResponse ?? Task.FromResult(EndedRecord);
    }

    /// <summary>削除を要求された記録を保持し、設定された応答を返します。</summary>
    /// <param name="record">削除を要求する記録。</param>
    /// <returns><see cref="DeleteResponse"/> に設定した応答。</returns>
    public Task DeleteTimeRecordAsync(TimeRecord record)
    {
        DeleteRequests.Add(record);
        return DeleteResponse;
    }

    /// <summary>復元を要求された記録を保持し、設定された応答を返します。</summary>
    /// <param name="record">復元を要求する記録。</param>
    /// <returns><see cref="RestoreResponse"/> に設定した応答。</returns>
    public Task RestoreTimeRecordAsync(TimeRecord record)
    {
        RestoreRequests.Add(record);
        return RestoreResponse;
    }
}
