namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>終了していない作業記録に、終了後にだけ行える操作を要求したことを示します。</summary>
public sealed class TimeRecordNotEndedException : Exception;
