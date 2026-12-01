using System.Text.Json;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Clockify;

/// <summary>終了済みの区間をClockifyの作業記録として登録する通信クライアントです。</summary>
internal sealed class ClockifyApiClient
{
    readonly HttpClient client;
    readonly string apiKey;

    /// <summary>Clockifyへの通信に使うHTTPクライアントとAPIキーを受け取ります。</summary>
    /// <param name="client">呼び出し側が管理するHTTPクライアント。</param>
    /// <param name="apiKey">Clockifyへの要求を認証するAPIキー。</param>
    public ClockifyApiClient(HttpClient client, string apiKey)
    {
        this.client = client;
        this.apiKey = apiKey;
    }

    /// <summary>指定したワークスペースに終了済みの区間を登録します。</summary>
    /// <param name="workspaceId">登録先のClockifyワークスペースのID。</param>
    /// <param name="interval">開始時刻と終了時刻が確定した区間。</param>
    /// <param name="projectId">登録先のClockifyプロジェクトのID。</param>
    /// <param name="cancellationToken">登録を取り消すためのトークン。</param>
    /// <returns>Clockifyが作成応答で返した記録のID。</returns>
    public async Task<string> CreateTimeEntryAsync(
        string workspaceId,
        (DateTimeOffset StartedAt, DateTimeOffset EndedAt) interval,
        string projectId,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/v1/workspaces/{workspaceId}/time-entries")
        {
            Content = JsonContent.Create(new
            {
                start = interval.StartedAt.ToUniversalTime(),
                end = interval.EndedAt.ToUniversalTime(),
                projectId
            })
        };
        request.Headers.Add("X-Api-Key", apiKey);

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);

        if (!body.RootElement.TryGetProperty("id", out var id))
        {
            throw new JsonException();
        }

        return id.GetString()!;
    }
}
