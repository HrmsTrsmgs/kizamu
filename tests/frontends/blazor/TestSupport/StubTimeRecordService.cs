using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.TestSupport;

/// <summary>画面とViewModelのテストで、通信なしに確定済みのDomainの記録を返します。</summary>
/// <param name="startedRecord">開始操作で返す記録。</param>
/// <param name="endedRecord">終了操作で返す記録。</param>
sealed class StubTimeRecordService(TimeRecord startedRecord, TimeRecord endedRecord) : ITimeRecordService
{
    public Task<ImmutableArray<TimeRecord>>? ListResponse { get; set; }
    public ImmutableArray<TimeRecord> Records { get; set; } = [];
    public TimeRecord StartedRecord { get; set; } = startedRecord;
    public Task<TimeRecord>? StartResponse { get; set; }
    public Task<TimeRecord>? EndResponse { get; set; }
    public int StartCount { get; private set; }
    public int ListCount { get; private set; }
    public TimeRecord EndedRecord { get; } = endedRecord;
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

    public Task<ImmutableArray<TimeRecord>> GetTimeRecordsAsync()
    {
        ListCount++;
        return ListResponse ?? Task.FromResult(Records);
    }

    public Task<TimeRecord> StartTimeRecordAsync()
    {
        StartCount++;
        return StartResponse ?? Task.FromResult(StartedRecord);
    }

    public Task<TimeRecord> EndTimeRecordAsync(TimeRecord record)
    {
        EndRequests.Add(record);
        return EndResponse ?? Task.FromResult(EndedRecord);
    }
}
