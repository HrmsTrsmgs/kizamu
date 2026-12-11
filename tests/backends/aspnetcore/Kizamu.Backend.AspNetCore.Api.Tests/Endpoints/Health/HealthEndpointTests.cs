using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Health;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>実際のルーティングを通して、起動確認に使う HTTP 応答の契約を検証します。</summary>
/// <param name="factory">テスト用の API ホストと通信するクライアントの作成元。</param>
public sealed class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    /// <summary>テスト用ホストに要求を送り、ケースの終了時に破棄するクライアント。</summary>
    readonly HttpClient client = factory.CreateClient();

    /// <summary>ヘルスチェックへの GET に対し、HTTP 200 と状態値 ok の JSON が返ることを確認します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 業務APIのヘルスチェックはHTTPOKと状態値okのJSONを返します()
    {
        using var response = await client.GetAsync("/api/health", CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>(CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Be(new HealthResponse("ok"));
    }

    /// <summary>このケースで作成した HTTP クライアントを解放します。</summary>
    public void Dispose() => client.Dispose();

    /// <summary>応答本文に状態値が含まれることを、必須プロパティとして読み取るための型。</summary>
    /// <param name="Status">サーバーから返された状態値。</param>
    sealed record HealthResponse(
        [property: JsonRequired] string Status);
}
