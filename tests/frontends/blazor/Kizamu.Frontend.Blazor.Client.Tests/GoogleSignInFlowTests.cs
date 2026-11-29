using Bunit;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

public sealed class GoogleSignInFlowTests : IDisposable
{
    readonly BunitContext context = new();
    readonly GoogleSignInButtonMock google = new();
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    readonly HttpClient client;

    public GoogleSignInFlowTests()
    {
        handler.RespondWithJson<TimeRecordResponse[]>([]);
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        context.Services.AddSingleton(client);
        context.Services.AddSingleton(google.Object);
        context.Services.AddTimeRecordGatewayFactory();
        context.ComponentFactories.AddStub<HealthStatusView>();
    }

    [Fact]
    public async Task Google認証後の初回一覧取得では受け取ったIDトークンをBearer認証で送ります()
    {
        var tested = context.Render<Client.App>();

        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));

        tested.WaitForAssertion(() =>
            handler.VerifyRequest(HttpMethod.Get, "/api/time-records", "Bearer google-id-token", Times.Once()));
    }

    [Fact]
    public async Task ログアウト後に再ログインすると新しいIDトークンをBearer認証で送ります()
    {
        var tested = context.Render<Client.App>();
        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        tested.WaitForAssertion(() =>
            handler.VerifyRequest(HttpMethod.Get, "/api/time-records", "Bearer google-id-token", Times.Once()));

        handler.Invocations.Clear();
        tested.FindAll("button").Single(it => it.TextContent == "ログアウト").Click();
        tested.WaitForAssertion(() => google.VerifyRendered(Times.Exactly(2)));
        await tested.InvokeAsync(() => google.NotifyCredentialAsync("next-id-token"));

        tested.WaitForAssertion(() =>
            handler.VerifyRequest(HttpMethod.Get, "/api/time-records", "Bearer next-id-token", Times.Once()));
    }

    public void Dispose()
    {
        context.Dispose();
        client.Dispose();
    }
}
