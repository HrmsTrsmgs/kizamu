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

    /// <summary>初回アクセス時に描画するアプリの画面です。</summary>
    IRenderedComponent<Client.App> Tested => field ??= context.Render<Client.App>();

    /// <summary>ログイン後の記録一覧HTTP要求を観測できる画面の前提を用意します。</summary>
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

    /// <summary>初回とログアウト後の再ログインのそれぞれで受け取ったIDトークンをBearer認証で送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回とログアウト後の再ログインでそれぞれのIDトークンをBearer認証で送ります()
    {
        await Tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        Tested.WaitForAssertion(
            () => handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer google-id-token", Times.Once()));

        handler.Invocations.Clear();
        Tested.FindAll("button").Single(it => it.TextContent == "ログアウト").Click();
        Tested.WaitForAssertion(() => google.ShouldHaveReceivedRenderRequest(Times.Exactly(2)));
        await Tested.InvokeAsync(() => google.NotifyCredentialAsync("next-id-token"));

        Tested.WaitForAssertion(
            () => handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer next-id-token", Times.Once()));
    }


    /// <summary>描画環境と認証付きの要求に使ったHTTPクライアントを解放します。</summary>
    public void Dispose()
    {
        context.Dispose();
        client.Dispose();
    }
}
