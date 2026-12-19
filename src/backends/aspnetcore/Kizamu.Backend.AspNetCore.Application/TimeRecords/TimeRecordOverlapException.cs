namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>修正後の終了時刻が本人の別の記録の開始時刻を超えたことを示します。</summary>
public sealed class TimeRecordOverlapException : Exception;
