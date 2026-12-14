namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>時刻修正の対象以外の作業記録が本人の保存先に存在することを示します。</summary>
public sealed class TimeRecordOverlapException : Exception;
