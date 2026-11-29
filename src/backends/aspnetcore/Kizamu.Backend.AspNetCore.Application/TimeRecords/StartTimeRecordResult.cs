namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>
/// 開始した作業記録を表します。
/// </summary>
/// <param name="Id">作業記録の識別子。</param>
/// <param name="StartedAt">作業記録を開始した時刻。</param>
public sealed record StartTimeRecordResult(
    Guid Id,
    DateTimeOffset StartedAt);
