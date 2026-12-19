namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>修正後の記録の期間が本人の別の記録と重なることを示します。</summary>
public sealed class TimeRecordOverlapException : Exception;
