namespace Kizamu.Backend.AspNetCore.Infrastructure.Clockify;

/// <summary>終了済みの区間をClockifyの作業記録として登録する通信クライアントです。登録処理は未実装です。</summary>
internal sealed class ClockifyApiClient
{
    /// <summary>Clockifyへの通信に使うHTTPクライアントとAPIキーを受け取ります。</summary>
    /// <param name="client">呼び出し側が管理するHTTPクライアント。</param>
    /// <param name="apiKey">Clockifyへの要求を認証するAPIキー。</param>
    public ClockifyApiClient(HttpClient client, string apiKey)
    {
    }

    /// <summary>指定したワークスペースに終了済みの区間を登録します。</summary>
    /// <param name="workspaceId">登録先のClockifyワークスペースのID。</param>
    /// <param name="interval">開始時刻と終了時刻が確定した区間。</param>
    /// <param name="projectId">登録先のClockifyプロジェクトのID。</param>
    /// <param name="cancellationToken">登録を取り消すためのトークン。</param>
    /// <returns>Clockifyが作成応答で返した記録のID。</returns>
    public Task<string> CreateTimeEntryAsync(
        string workspaceId,
        (DateTimeOffset StartedAt, DateTimeOffset EndedAt) interval,
        string projectId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
