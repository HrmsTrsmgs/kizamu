using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Json;
using Moq;
using Moq.Protected;

namespace Kizamu.Frontend.Blazor.TestSupport;

/// <summary>実際の通信をせず、HTTP応答の設定と送信要求の検証を行います。</summary>
public static class HttpMessageHandlerMocks
{
    const string SendAsyncMethod = "SendAsync";

    /// <summary>応答を明示的に設定してから使うHTTPハンドラーのモックを作成します。</summary>
    public static Mock<HttpMessageHandler> Create()
    {
        var handler = new Mock<HttpMessageHandler> { CallBase = true };
        handler.RespondWith(() => throw new InvalidOperationException("Configure a response before sending a test HTTP request."));
        return handler;
    }

    /// <summary>各要求に対して指定した内容のJSON応答を新しく返すよう設定します。</summary>
    public static void RespondWithJson<T>(this Mock<HttpMessageHandler> handler, T body, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        handler.RespondWith(() => new HttpResponseMessage(statusCode) { Content = JsonContent.Create(body) });

    /// <summary>要求ごとに応答を生成するファクトリーを設定します。</summary>
    public static void RespondWith(this Mock<HttpMessageHandler> handler, Func<HttpResponseMessage> createResponse) =>
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(SendAsyncMethod, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns(() => Task.FromResult(createResponse()));

    /// <summary>指定したメソッド、パス、認証ヘッダーを持つ要求の回数と、要求全体の回数を確認します。</summary>
    public static void VerifyRequest(this Mock<HttpMessageHandler> handler, HttpMethod method, string path, string? authorization, Times times) =>
        VerifyRequests(
            handler,
            it => it.Method == method && it.RequestUri != null && it.RequestUri.AbsolutePath == path
                && AuthorizationOf(it) == authorization,
            times);

    /// <summary>指定した認証ヘッダーを持つ要求の回数と、要求全体の回数を確認します。</summary>
    public static void VerifyAuthorization(this Mock<HttpMessageHandler> handler, string authorization, Times times) =>
        VerifyRequests(handler, it => AuthorizationOf(it) == authorization, times);

    static string? AuthorizationOf(HttpRequestMessage request) => request.Headers.Authorization?.ToString();

    static void VerifyRequests(Mock<HttpMessageHandler> handler, Expression<Func<HttpRequestMessage, bool>> matches, Times times)
    {
        var send = handler.Protected();
        send.Verify(SendAsyncMethod, times, ItExpr.Is(matches), ItExpr.IsAny<CancellationToken>());
        send.Verify(SendAsyncMethod, times, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
    }
}
