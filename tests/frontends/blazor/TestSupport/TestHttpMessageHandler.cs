using System.Net;
using System.Net.Http.Json;

namespace Kizamu.Frontend.Blazor.TestSupport;

/// <summary>HTTP要求を記録し、実際の通信をせず設定された応答を返します。</summary>
public sealed class TestHttpMessageHandler : HttpMessageHandler
{
    /// <summary>受け取った要求のHTTPメソッド、パス、送信時点の認証ヘッダーを要求順に保持します。</summary>
    public List<(HttpMethod Method, string Path, string? Authorization)> Requests { get; } = [];
    /// <summary>各要求への応答を生成します。要求を送る前に設定が必要です。</summary>
    public Func<HttpRequestMessage, Task<HttpResponseMessage>> Respond { get; set; } =
        _ => throw new InvalidOperationException("Configure a response before sending a test HTTP request.");

    /// <summary>各要求に対して指定した内容のJSON応答を新しく返します。</summary>
    /// <param name="body">応答のJSONに含める内容。</param>
    /// <param name="statusCode">応答のステータスコード。</param>
    public void RespondWithJson<T>(T body, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        Respond = _ => JsonResponse(body, statusCode);

    static Task<HttpResponseMessage> JsonResponse<T>(T body, HttpStatusCode statusCode) =>
        Task.FromResult(new HttpResponseMessage(statusCode) { Content = JsonContent.Create(body) });

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.Method, request.RequestUri?.AbsolutePath ?? "", request.Headers.Authorization?.ToString()));
        return Respond(request);
    }
}
