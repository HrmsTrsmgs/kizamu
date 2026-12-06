namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>記録中のプロジェクトで新たに作業記録を開始しようとしたことを示します。</summary>
public sealed class TimeRecordAlreadyRecordingException : Exception;
