using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Clockify;

/// <summary>終了済みのKizamu記録をClockifyへ送信する操作です。</summary>
public sealed class ClockifyTimeEntrySender
{
    /// <summary>Clockifyへの通信境界を受け取ります。</summary>
    /// <param name="client">Clockifyの記録を作成するクライアント。</param>
    public ClockifyTimeEntrySender(IClockifyTimeEntryClient client)
    {
    }

    /// <summary>終了済みの記録を指定先へ送信します。</summary>
    /// <param name="record">送信する終了済みの記録。</param>
    /// <param name="destination">記録の送信先。</param>
    /// <param name="cancellationToken">送信操作を取り消すためのトークン。</param>
    /// <returns>送信操作の完了を表すタスク。</returns>
    /// <exception cref="NotImplementedException">送信操作は未実装です。</exception>
    public Task SendAsync(TimeRecord record, ClockifyDestination destination, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
