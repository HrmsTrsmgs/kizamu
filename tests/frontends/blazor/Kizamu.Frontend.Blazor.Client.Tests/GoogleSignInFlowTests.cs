using Bunit;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

/// <summary>ログイン時に受け取ったIDトークンが初回一覧取得のHTTP要求に届くまでの接続を検証します。</summary>
public sealed class GoogleSignInFlowTests : IDisposable
{
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>JavaScriptを起動せずに描画要求と認証結果の通知を扱うボタンの代役です。</summary>
    readonly GoogleSignInButtonMock google = new();
    /// <summary>指定したAPI応答を返し、実際に送られたHTTP要求を検証するためのハンドラーです。</summary>
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client;

    /// <summary>模擬HTTPハンドラーとボタンを登録し、認証通知から実際の記録クライアントへの接続を用意します。</summary>
    public GoogleSignInFlowTests()
    {
        handler.RespondWithJson<object[]>([]);
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        context.Services.AddSingleton(client);
        context.Services.AddSingleton(google.Object);
        context.Services.AddTimeRecordGatewayFactory();
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => ProjectGatewayMocks.Create());
        context.ComponentFactories.AddStub<HealthStatusView>();
    }

    /// <summary>Google認証後の初回一覧取得では受け取ったIDトークンをBearer認証で送ります。</summary>
    [Fact]
    public async Task Google認証後の初回一覧取得では受け取ったIDトークンをBearer認証で送ります()
    {
        var tested = context.Render<Client.App>();

        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));

        tested.WaitForAssertion(() =>
            handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer google-id-token", Times.Once()));
    }

    /// <summary>再ログイン後は新しく受け取ったトークンで記録一覧を要求することを確認します。</summary>
    [Fact]
    public async Task ログアウト後に再ログインすると新しいIDトークンをBearer認証で送ります()
    {
        var tested = context.Render<Client.App>();
        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        tested.WaitForAssertion(() =>
            handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer google-id-token", Times.Once()));

        handler.Invocations.Clear();
        tested.FindAll("button").Single(it => it.TextContent == "ログアウト").Click();
        tested.WaitForAssertion(() => google.ShouldHaveReceivedRenderRequest(Times.Exactly(2)));
        await tested.InvokeAsync(() => google.NotifyCredentialAsync("next-id-token"));

        tested.WaitForAssertion(() =>
            handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer next-id-token", Times.Once()));
    }


    /// <summary>描画環境と認証付きの要求に使ったHTTPクライアントを解放します。</summary>
    public void Dispose()
    {
        context.Dispose();
        client.Dispose();
    }
}
