using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Infrastructure.Health;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.Health;

public sealed class HealthApiClientTests : IDisposable
{
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    readonly HttpClient client;
    readonly HealthApiClient tested;

    public HealthApiClientTests()
    {
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        tested = new(client);
        handler.RespondWithJson(new { status = "ok" });
    }

    [Fact]
    public async Task サーバーの接続確認では正常性確認APIへGET要求を送ります()
    {
        await tested.CheckHealthAsync();

        handler.VerifyRequest(HttpMethod.Get, "/api/health", authorization: null, Times.Once());
    }

    [Fact]
    public async Task 正常性確認APIが成功し本文のstatusがokなら接続確認はtrueを返します()
    {
        (await tested.CheckHealthAsync()).Should().BeTrue();
    }

    [Fact]
    public async Task 正常性確認APIの成功応答のJSONでstatusのプロパティ名が大文字でも値がokなら接続確認はtrueを返します()
    {
        handler.RespondWithJson(new Dictionary<string, string> { ["STATUS"] = "ok" });

        (await tested.CheckHealthAsync()).Should().BeTrue();
    }

    [Fact]
    public async Task 正常性確認APIの成功応答のJSONでstatusが文字列でないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { status = 42 });

        var 操作 = () => tested.CheckHealthAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    [Fact]
    public async Task 正常性確認APIがHTTPエラーを返すと接続確認はfalseを返します()
    {
        handler.RespondWith(() => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        (await tested.CheckHealthAsync()).Should().BeFalse();
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"status\":\"error\"}")]
    [InlineData("null")]
    public async Task 正常性確認APIが成功しても本文のstatusがokでなければ接続確認はfalseを返します(string json)
    {
        handler.RespondWith(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });

        (await tested.CheckHealthAsync()).Should().BeFalse();
    }

    public void Dispose() => client.Dispose();
}
