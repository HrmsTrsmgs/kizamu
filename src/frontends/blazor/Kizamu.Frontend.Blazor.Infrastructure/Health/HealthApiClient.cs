using System.Net.Http.Json;
using Kizamu.Frontend.Blazor.Presentation.Health;

namespace Kizamu.Frontend.Blazor.Infrastructure.Health;

/// <summary>サーバーの正常性を確認します。HttpClientは呼び出し側が管理します。</summary>
/// <param name="client">サーバーを基底URIとするHTTPクライアント。</param>
public sealed class HealthApiClient(HttpClient client) : IHealthGateway
{
    /// <summary>正常性確認APIが正常な状態を返すか確認します。</summary>
    /// <returns>HTTP応答が成功し、statusがokの場合にtrue。</returns>
    public async Task<bool> CheckHealthAsync()
    {
        using var response = await client.GetAsync("api/health");
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        return (await response.Content.ReadFromJsonAsync(ApiResponseJsonContext.Default.HealthResponse))?.Status == "ok";
    }
}
