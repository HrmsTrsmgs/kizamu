using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Json;
using Moq;
using Moq.Protected;

namespace Kizamu.Frontend.Blazor.TestSupport;

/// <summary>実際の通信をせず、HTTP応答の設定と送信要求の検証を行います。</summary>
public static class HttpMessageHandlerMocks
{
    /// <summary>保護メソッドの呼び出し設定・検証の両方で使うHTTP送信メソッド名です。</summary>
    const string SendAsyncMethod = "SendAsync";

    /// <summary>応答を明示的に設定してから使うHTTPハンドラーのモックを作成します。</summary>
    public static Mock<HttpMessageHandler> Create()
    {
        var handler = new Mock<HttpMessageHandler> { CallBase = true };
        handler.RespondWith(() => throw new InvalidOperationException("Configure a response before sending a test HTTP request."));
        return handler;
    }

    /// <summary>一つのHTTPハンドラー上で、返す応答と観測する送信要求を設定・照合します。</summary>
    extension(Mock<HttpMessageHandler> self)
    {
        /// <summary>各要求に対して指定した内容のJSON応答を新しく返すよう設定します。</summary>
        public void RespondWithJson<T>(T body, HttpStatusCode statusCode = HttpStatusCode.OK) =>
            self.RespondWith(() => JsonResponse(body, statusCode));

        /// <summary>指定した内容と状態のJSON応答を返すよう設定し、受け取った要求のメディアタイプと本文を確認用のタスクで返します。</summary>
        public Task<(string? MediaType, string Body)> RespondWithJsonCapturingContent<T>(T body, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            var captured = new TaskCompletionSource<(string?, string)>();
            self.RespondWith(async (request, cancellationToken) =>
            {
                var content = request.Content ?? throw new InvalidOperationException("Capturing a request requires request content.");
                captured.SetResult((content.Headers.ContentType?.MediaType, await content.ReadAsStringAsync(cancellationToken)));
                return JsonResponse(body, statusCode);
            });
            return captured.Task;
        }

        /// <summary>要求ごとに応答を生成するファクトリーを設定します。</summary>
        public void RespondWith(Func<HttpResponseMessage> createResponse) =>
            self.RespondWith((_, _) => Task.FromResult(createResponse()));

        /// <summary>要求とキャンセルトークンを受け取り、要求ごとに応答を生成する処理を設定します。</summary>
        public void RespondWith(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> createResponse) =>
            self.Protected()
                .Setup<Task<HttpResponseMessage>>(SendAsyncMethod, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .Returns(createResponse);

        /// <summary>指定したメソッド、パス、認証ヘッダーを持つ要求の回数と、要求全体の回数を確認します。</summary>
        public void ShouldHaveReceivedOnlyRequests(HttpMethod method, string path, string? authorization, Times times) =>
            ShouldHaveReceivedOnlyMatchingRequests(
                self,
                it => it.Method == method && it.RequestUri != null && it.RequestUri.AbsolutePath == path
                    && AuthorizationOf(it) == authorization,
                times);
    }

    /// <summary>指定した状態と、内容をJSONにした本文を持つ応答を作ります。</summary>
    static HttpResponseMessage JsonResponse<T>(T body, HttpStatusCode statusCode) =>
        new(statusCode) { Content = JsonContent.Create(body) };

    /// <summary>ヘッダーの有無を含めて照合できるよう、要求の認証方式と資格情報を文字列で読み取ります。</summary>
    static string? AuthorizationOf(HttpRequestMessage request) => request.Headers.Authorization?.ToString();

    /// <summary>条件に一致する要求の回数と全要求の回数を照合し、余分な要求も検出します。</summary>
    static void ShouldHaveReceivedOnlyMatchingRequests(Mock<HttpMessageHandler> handler, Expression<Func<HttpRequestMessage, bool>> matches, Times times)
    {
        var send = handler.Protected();
        send.Verify(SendAsyncMethod, times, ItExpr.Is(matches), ItExpr.IsAny<CancellationToken>());
        send.Verify(SendAsyncMethod, times, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
    }
}
