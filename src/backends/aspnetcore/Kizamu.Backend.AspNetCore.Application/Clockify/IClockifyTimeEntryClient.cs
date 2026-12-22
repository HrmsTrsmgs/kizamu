namespace Kizamu.Backend.AspNetCore.Application.Clockify;

/// <summary>Clockifyに作業記録を作成するための通信境界です。</summary>
public interface IClockifyTimeEntryClient
{
    /// <summary>指定された送信先に区間を作業記録として作成します。</summary>
    /// <param name="destination">記録の送信先。</param>
    /// <param name="interval">送信する開始時刻と終了時刻。</param>
    /// <param name="cancellationToken">作成要求を取り消すためのトークン。</param>
    /// <returns>Clockifyが作成応答で返した記録のID。</returns>
    Task<string> CreateTimeEntryAsync(
        ClockifyDestination destination,
        (DateTimeOffset StartedAt, DateTimeOffset EndedAt) interval,
        CancellationToken cancellationToken);
}
