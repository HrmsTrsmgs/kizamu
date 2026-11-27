using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

/// <summary>作業記録ViewModelのテストで応答を切り替え、操作の回数と終了要求の順序を記録します。</summary>
/// <param name="startedRecord">開始操作で返す記録。</param>
/// <param name="endedRecord">終了操作で返す記録。</param>
sealed class StubTimeRecordService(
    TimeRecord startedRecord,
    TimeRecord endedRecord)
    : ITimeRecordService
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
    /// <summary>開始操作を要求された回数です。</summary>
    public int StartCount { get; private set; }
    /// <summary>一覧取得を要求された回数です。</summary>
    public int ListCount { get; private set; }
    /// <summary>終了の応答を個別に指定していない場合に返す記録です。</summary>
    public TimeRecord EndedRecord { get; } = endedRecord;
    /// <summary>終了を要求された記録を、要求順に保持します。</summary>
    public List<TimeRecord> EndRequests { get; } = [];

    /// <summary>一覧の応答を、呼び出し側が完了させるまで保留します。</summary>
    public TaskCompletionSource<ImmutableArray<TimeRecord>> DelayListResponse()
    {
        var response = new TaskCompletionSource<ImmutableArray<TimeRecord>>();
        ListResponse = response.Task;
        return response;
    }

    /// <summary>開始の応答を、呼び出し側が成功または失敗を返すまで保留します。</summary>
    public TaskCompletionSource<TimeRecord> DelayStartResponse()
    {
        var response = new TaskCompletionSource<TimeRecord>();
        StartResponse = response.Task;
        return response;
    }

    /// <summary>終了の応答を、呼び出し側が成功または失敗を返すまで保留します。</summary>
    public TaskCompletionSource<TimeRecord> DelayEndResponse()
    {
        var response = new TaskCompletionSource<TimeRecord>();
        EndResponse = response.Task;
        return response;
    }

    /// <summary>一覧取得の回数を記録し、設定された応答を返します。</summary>
    public Task<ImmutableArray<TimeRecord>> GetTimeRecordsAsync()
    {
        ListCount++;
        return ListResponse ?? Task.FromResult(Records);
    }

    /// <summary>開始操作の回数を記録し、設定された応答を返します。</summary>
    public Task<TimeRecord> StartTimeRecordAsync()
    {
        StartCount++;
        return StartResponse ?? Task.FromResult(StartedRecord);
    }

    /// <summary>終了を要求された記録を保持し、設定された応答を返します。</summary>
    /// <param name="record">終了を要求する記録。</param>
    public Task<TimeRecord> EndTimeRecordAsync(TimeRecord record)
    {
        EndRequests.Add(record);
        return EndResponse ?? Task.FromResult(EndedRecord);
    }
}
