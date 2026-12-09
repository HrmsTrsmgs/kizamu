using System.Net;
using System.Text;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Yarp.ReverseProxy.Forwarder;

namespace Kizamu.Frontend.Blazor.Server.Tests.Hosting;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>画面配信サーバーが業務APIへ中継する要求と、呼び出し元へ返す応答を検証します。</summary>
public sealed class ApiProxyTests : IDisposable
{
    /// <summary>転送先に届く要求を記録し、テストで指定した応答を返す模擬バックエンドです。</summary>
    readonly BackendRequestRecorder backend = new();
    /// <summary>業務APIへの転送を観測できる画面配信ホストのファクトリーです。</summary>
    readonly WebApplicationFactory<global::Program> factory;
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client;

    /// <summary>外部通信せず、画面配信サーバーを経由した業務APIへの要求と応答を観測できる前提を用意します。</summary>
    public ApiProxyTests()
    {
        factory = CreateFactoryWithApiBackend("http://configured-backend/", backend);
        client = factory.CreateClient();
    }

    /// <summary>画面配信サーバーは要求のパスとクエリを保って設定先の業務APIへ中継します。</summary>
    /// <param name="path">画面配信サーバーに要求し、転送先で維持されることを期待するパスとクエリ。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData("/api/time-records?project=sample&limit=2")]
    [InlineData("/api/time-records/start?source=blazor")]
    [InlineData("/api/does-not-exist")]
    public async Task 画面配信サーバーは要求のパスとクエリを保って設定先の業務APIへ中継します(string path)
    {
        using var response = await 要求を送る(path: path);

        backend.Uri.Should().Be(new Uri($"http://configured-backend{path}"));
    }

    /// <summary>画面配信サーバーは元のHTTPメソッドで業務APIへ要求を中継します。</summary>
    /// <param name="method">中継前後で一致することを期待する HTTP メソッド。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task 画面配信サーバーは元のHTTPメソッドで業務APIへ要求を中継します(string method)
    {
        using var response = await 要求を送る(method: method);

        backend.Method.Should().Be(method);
    }

    /// <summary>画面配信サーバーは本文のない要求を本文なしで業務APIへ中継します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 画面配信サーバーは本文のない要求を本文なしで業務APIへ中継します()
    {
        using var response = await 要求を送る();

        backend.Method.Should().NotBeNull();
        backend.Body.Should().BeNull();
    }

    /// <summary>画面配信サーバーは元の要求本文とメディアタイプを保って業務APIへ中継します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 画面配信サーバーは元の要求本文とメディアタイプを保って業務APIへ中継します()
    {
        const string 本文 = "{\"projectId\":\"sample\"}";

        using var response = await 要求を送る(method: "POST", body: 本文);

        backend.Body.Should().Be(本文);
        backend.MediaType.Should().Be("application/json");
    }

    /// <summary>画面配信サーバーは業務APIの応答と同じステータスコードを返します。</summary>
    /// <param name="statusCode">模擬バックエンドが返し、画面配信サーバーの応答にも保たれることを期待する HTTP ステータス。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task 画面配信サーバーは業務APIの応答と同じステータスコードを返します(HttpStatusCode statusCode)
    {
        using var response = await 要求を送る(statusCode: statusCode);

        response.StatusCode.Should().Be(statusCode);
    }

    /// <summary>画面配信サーバーは業務APIのJSON応答本文を同じメディアタイプで返します。</summary>
    /// <param name="statusCode">同じ JSON 本文とメディアタイプの応答を検証する際に模擬バックエンドが返す HTTP ステータス。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task 画面配信サーバーは業務APIのJSON応答本文を同じメディアタイプで返します(HttpStatusCode statusCode)
    {
        using var response = await 要求を送る(statusCode: statusCode);

        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/json");
        (await response.Content.ReadAsStringAsync(CancellationToken)).Should().Be("{\"id\":\"backend-response\"}");
    }

    /// <summary>指定したメソッド・パス・本文で画面配信サーバーに要求し、中継後の応答を受け取ります。</summary>
    /// <param name="method">中継元の画面配信サーバーへ送る HTTP メソッド。</param>
    /// <param name="path">中継するパスとクエリを含む要求 URI。</param>
    /// <param name="body">JSON の要求本文。null なら本文なしで送ります。</param>
    /// <param name="statusCode">中継先の模擬バックエンドが返す HTTP ステータス。</param>
    /// <returns>中継後に画面配信サーバーから得た HTTP 応答を返すタスク。応答は呼び出し側で破棄します。</returns>
    async Task<HttpResponseMessage> 要求を送る(
        string method = "GET", string path = "/api/time-records", string? body = null, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        backend.StatusCode = statusCode;
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        return await client.SendAsync(request, CancellationToken);
    }

    /// <summary>要求用クライアント、画面配信ホスト、転送先のハンドラーを解放します。</summary>
    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        backend.Dispose();
    }

    /// <summary>業務API宛ての転送を指定の模擬バックエンドで受け取るテスト用ホストを構成します。</summary>
    /// <param name="backendAddress">業務 API の転送先としてホストへ設定するアドレス。</param>
    /// <param name="backend">外部通信の代わりに中継要求を受信して応答する模擬バックエンド。</param>
    /// <returns>指定された転送先と通信の代役を設定した画面配信サーバーのテストホスト用ファクトリー。呼び出し側で破棄します。</returns>
    static WebApplicationFactory<global::Program> CreateFactoryWithApiBackend(
        string backendAddress, BackendRequestRecorder backend) =>
        new WebApplicationFactory<global::Program>()
            .WithWebHostBuilder(
                builder =>
                {
                    builder.ConfigureAppConfiguration(
                        (_, configuration) => configuration.AddInMemoryCollection(
                            new Dictionary<string, string?>
                            {
                                ["ReverseProxy:Clusters:backend:Destinations:backend:Address"] = backendAddress,
                            }));
                    builder.ConfigureServices(
                        services => services.Replace(
                            ServiceDescriptor.Singleton<IForwarderHttpClientFactory>(backend)));
                });

    /// <summary>転送先の業務APIを代行し、受け取った要求を保持して指定の状態コードを返します。</summary>
    sealed class BackendRequestRecorder : HttpMessageHandler, IForwarderHttpClientFactory
    {
        /// <summary>模擬バックエンドが中継元に返すHTTPステータスコードです。</summary>
        public HttpStatusCode StatusCode { get; set; }
        /// <summary>バックエンドに実際に届いたHTTP要求のメソッドです。</summary>
        public string? Method { get; set; }
        /// <summary>バックエンドが受け取ったパスとクエリを照合するための転送先URIです。</summary>
        public Uri? Uri { get; set; }
        /// <summary>転送後の要求から読み取った本文。本文を持たない要求ではnullです。</summary>
        public string? Body { get; set; }
        /// <summary>バックエンドで観測した要求本文のメディアタイプです。</summary>
        public string? MediaType { get; set; }

        /// <summary>中継要求をこの模擬バックエンドへ送るクライアントを作ります。クライアントの破棄でバックエンドは破棄されません。</summary>
        /// <param name="context">中継先のHTTPクライアント作成条件。条件にかかわらずこの模擬バックエンドを使用します。</param>
        /// <returns>この模擬バックエンドに中継要求を送るHTTPクライアント。呼び出し側で破棄してもバックエンドは保持されます。</returns>
        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) => new(this, disposeHandler: false);

        /// <summary>転送先に届いた要求を記録し、指定のステータスとJSON本文を持つ応答を返します。</summary>
        /// <param name="request">中継先として実際に受信し、メソッド、URI、本文、メディアタイプを記録する要求。</param>
        /// <param name="cancellationToken">要求本文の非同期読み取りを取り消すためのトークン。</param>
        /// <returns>指定の HTTP ステータスと固定の JSON 本文を持つ模擬応答を返すタスク。</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method.Method;
            Uri = request.RequestUri;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            MediaType = request.Content?.Headers.ContentType?.MediaType;
            return
                new(StatusCode)
                {
                    Content = new StringContent("{\"id\":\"backend-response\"}", Encoding.UTF8, "application/json"),
                };
        }
    }
}
