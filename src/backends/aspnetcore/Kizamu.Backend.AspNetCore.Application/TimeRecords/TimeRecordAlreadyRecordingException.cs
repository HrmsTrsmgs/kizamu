namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>同じ対象で記録が進行中のときに、二件目の作業記録を開始しようとしたことを示します。</summary>
public sealed class TimeRecordAlreadyRecordingException : Exception;
