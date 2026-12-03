using System.Net.Http.Json;
using Kizamu.Frontend.Blazor.Presentation.Health;

namespace Kizamu.Frontend.Blazor.Infrastructure.Health;

/// <summary>サーバーの正常性を確認します。HttpClientは呼び出し側が管理します。</summary>
/// <param name="client">サーバーを基底URIとするHTTPクライアント。</param>
public sealed class HealthApiClient(HttpClient client) : IHealthGateway
{
    /// <summary>正常性確認APIが正常な状態を返すか確認します。</summary>
    /// <returns>HTTP応答が成功し、statusがokの場合にtrue。</returns>
    /// <exception cref="HttpRequestException">サーバーから応答を受け取る前に通信が失敗した場合。</exception>
    /// <exception cref="System.Text.Json.JsonException">成功応答が不正な JSON の場合、または status を文字列として読み取れない場合。</exception>
    public async Task<bool> CheckHealthAsync()
    {
        using var response = await client.GetAsync("api/health");
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        return (await response.Content.ReadFromJsonAsync(ApiJsonContext.Default.HealthResponse))?.Status == "ok";
    }
}
