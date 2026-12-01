namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>
/// 開始した作業記録を表します。
/// </summary>
/// <param name="Id">作業記録の識別子。</param>
/// <param name="StartedAt">作業記録を開始した時刻。</param>
/// <param name="ProjectId">所属プロジェクトの識別子。未指定の場合はnull。</param>
public sealed record StartTimeRecordResult(
    Guid Id,
    DateTimeOffset StartedAt,
    string? ProjectId);
