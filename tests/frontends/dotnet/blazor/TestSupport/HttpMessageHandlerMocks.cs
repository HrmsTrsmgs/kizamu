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
    /// <returns>応答設定前の送信は失敗し、設定後は外部通信せず応答を返す HTTP ハンドラーのモック。</returns>
    public static Mock<HttpMessageHandler> Create()
    {
        var handler = new Mock<HttpMessageHandler> { CallBase = true };
        handler.RespondWith(() => throw new InvalidOperationException("Configure a response before sending a test HTTP request."));
        return handler;
    }

    /// <summary>一つのHTTPハンドラー上で、返す応答と観測する送信要求を設定・照合します。</summary>
    /// <param name="self">HTTP 送信の応答と要求履歴を設定・検査するハンドラーのモック。</param>
    extension(Mock<HttpMessageHandler> self)
    {
        /// <summary>各要求に対して指定した内容のJSON応答を新しく返すよう設定します。</summary>
        /// <typeparam name="T">JSON 本文としてシリアライズするデータの型。</typeparam>
        /// <param name="body">各 HTTP 応答の JSON 本文として返すデータ。</param>
        /// <param name="statusCode">指定の JSON と組み合わせて返す HTTP ステータス。省略時は正常応答。</param>
        public void RespondWithJson<T>(T body, HttpStatusCode statusCode = HttpStatusCode.OK) =>
            self.RespondWith(() => new HttpResponseMessage(statusCode) { Content = JsonContent.Create(body) });

        /// <summary>要求ごとに応答を生成するファクトリーを設定します。</summary>
        /// <param name="createResponse">各要求に対して新しい HTTP 応答を生成する関数。</param>
        public void RespondWith(Func<HttpResponseMessage> createResponse) =>
            self.RespondWith((_, _) => Task.FromResult(createResponse()));

        /// <summary>要求とキャンセルトークンを受け取り、要求ごとに応答を生成する処理を設定します。</summary>
        /// <param name="createResponse">送信された要求とキャンセルトークンを受け取り、HTTP 応答のタスクを生成する関数。</param>
        public void RespondWith(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> createResponse) =>
            self.Protected()
                .Setup<Task<HttpResponseMessage>>(SendAsyncMethod, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .Returns(createResponse);

        /// <summary>指定したメソッドとパスを持つ要求だけが期待回数送られたことを確認します。</summary>
        /// <param name="method">送信された要求に期待するHTTPメソッド。</param>
        /// <param name="path">送信された要求URIの絶対パス部分として期待する値。</param>
        /// <param name="times">指定条件に一致する要求と全体の要求の両方に期待する回数。</param>
        public void ShouldHaveReceivedOnlyRequests(HttpMethod method, string path, Times times) =>
            ShouldHaveReceivedOnlyMatchingRequests(
                self,
                it => it.Method == method && it.RequestUri != null && it.RequestUri.AbsolutePath == path,
                times);

        /// <summary>指定したメソッド・パス・認証ヘッダーを持つ要求だけが期待回数送られたことを確認します。</summary>
        /// <param name="method">送信された要求に期待する HTTP メソッド。</param>
        /// <param name="path">送信された要求 URI の絶対パス部分として期待する値。</param>
        /// <param name="authorization">期待する認証ヘッダー全体の値。null なら認証ヘッダーもないことを検証します。</param>
        /// <param name="times">指定条件に一致する要求と全体の要求の両方に期待する回数。</param>
        public void ShouldHaveReceivedOnlyRequests(HttpMethod method, string path, string? authorization, Times times) =>
            ShouldHaveReceivedOnlyMatchingRequests(
                self,
                it => it.Method == method && it.RequestUri != null && it.RequestUri.AbsolutePath == path
                    && AuthorizationOf(it) == authorization,
                times);
    }

    /// <summary>要求の認証方式と資格情報を含むヘッダー値を取得します。認証情報がなければnullです。</summary>
    /// <param name="request">認証ヘッダーの有無と値を読み取る HTTP 要求。</param>
    /// <returns>認証方式と資格情報を含むヘッダー値。認証情報がなければ null。</returns>
    static string? AuthorizationOf(HttpRequestMessage request) => request.Headers.Authorization?.ToString();

    /// <summary>指定条件の要求だけが期待回数送られたことを確認します。</summary>
    /// <param name="handler">送信要求の履歴を調べる HTTP ハンドラーのモック。</param>
    /// <param name="matches">期待する送信要求の条件を判定する式。</param>
    /// <param name="times">条件に一致する要求数および全要求数に期待する回数。</param>
    static void ShouldHaveReceivedOnlyMatchingRequests(Mock<HttpMessageHandler> handler, Expression<Func<HttpRequestMessage, bool>> matches, Times times)
    {
        var send = handler.Protected();
        send.Verify(SendAsyncMethod, times, ItExpr.Is(matches), ItExpr.IsAny<CancellationToken>());
        send.Verify(SendAsyncMethod, times, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
    }
}
