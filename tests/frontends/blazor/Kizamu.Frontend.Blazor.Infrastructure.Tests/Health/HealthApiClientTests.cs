using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Infrastructure.Health;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.Health;

/// <summary>接続確認APIへのGET要求と、HTTP状態・応答本文に応じた結果を検証します。</summary>
public sealed class HealthApiClientTests : IDisposable
{
    /// <summary>指定したAPI応答を返し、実際に送られたHTTP要求を検証するためのハンドラーです。</summary>
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client;
    /// <summary>模擬HTTP応答を接続の成否に変換するクライアントです。</summary>
    readonly HealthApiClient tested;

    /// <summary>正常な状態値を既定の応答に設定した接続確認クライアントを用意します。</summary>
    public HealthApiClientTests()
    {
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        tested = new(client);
        handler.RespondWithJson(new { status = "ok" });
    }

    /// <summary>サーバーの接続確認では正常性確認APIへGET要求を送ります。</summary>
    [Fact]
    public async Task サーバーの接続確認では正常性確認APIへGET要求を送ります()
    {
        await tested.CheckHealthAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/health", authorization: null, Times.Once());
    }

    /// <summary>正常性確認APIが成功しJSONのstatusがokなら接続確認はtrueを返します。</summary>
    [Fact]
    public async Task 正常性確認APIが成功しJSONのstatusがokなら接続確認はtrueを返します()
    {
        (await tested.CheckHealthAsync()).Should().BeTrue();
    }

    /// <summary>正常性確認APIの成功応答のJSONでstatusが文字列でないとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task 正常性確認APIの成功応答のJSONでstatusが文字列でないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { status = 42 });

        var 操作 = () => tested.CheckHealthAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>正常性確認APIがHTTPエラーを返すと接続確認はfalseを返します。</summary>
    [Fact]
    public async Task 正常性確認APIがHTTPエラーを返すと接続確認はfalseを返します()
    {
        handler.RespondWith(() => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        (await tested.CheckHealthAsync()).Should().BeFalse();
    }

    /// <summary>正常性確認APIが成功してもJSONのstatusがokでなければ接続確認はfalseを返します。</summary>
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"status\":\"error\"}")]
    [InlineData("null")]
    public async Task 正常性確認APIが成功してもJSONのstatusがokでなければ接続確認はfalseを返します(string json)
    {
        handler.RespondWith(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });

        (await tested.CheckHealthAsync()).Should().BeFalse();
    }

    /// <summary>このテストケースが所有するHTTPクライアントを解放します。</summary>
    public void Dispose() => client.Dispose();
}
