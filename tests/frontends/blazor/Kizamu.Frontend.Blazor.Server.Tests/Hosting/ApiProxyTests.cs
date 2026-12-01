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

public sealed class ApiProxyTests : IDisposable
{
    readonly BackendRequestRecorder backend = new();
    readonly WebApplicationFactory<global::Program> factory;
    readonly HttpClient client;

    public ApiProxyTests()
    {
        factory = CreateFactoryWithApiBackend("http://configured-backend/", backend);
        client = factory.CreateClient();
    }

    [Theory]
    [InlineData("/api/time-records?project=sample&limit=2")]
    [InlineData("/api/time-records/start?source=blazor")]
    [InlineData("/api/does-not-exist")]
    public async Task 画面配信サーバーは要求のパスとクエリを保って設定先の業務APIへ中継します(string path)
    {
        using var response = await 要求を送る(path: path);

        backend.Uri.Should().Be(new Uri($"http://configured-backend{path}"));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task 画面配信サーバーは元のHTTPメソッドで業務APIへ要求を中継します(string method)
    {
        using var response = await 要求を送る(method: method);

        backend.Method.Should().Be(method);
    }

    [Fact]
    public async Task 画面配信サーバーは本文のない要求を本文なしで業務APIへ中継します()
    {
        using var response = await 要求を送る();

        backend.Method.Should().NotBeNull();
        backend.Body.Should().BeNull();
    }

    [Fact]
    public async Task 画面配信サーバーは元の要求本文とメディアタイプを保って業務APIへ中継します()
    {
        const string 本文 = "{\"projectId\":\"sample\"}";

        using var response = await 要求を送る(method: "POST", body: 本文);

        backend.Body.Should().Be(本文);
        backend.MediaType.Should().Be("application/json");
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task 画面配信サーバーは業務APIの応答と同じステータスコードを返します(HttpStatusCode statusCode)
    {
        using var response = await 要求を送る(statusCode: statusCode);

        response.StatusCode.Should().Be(statusCode);
    }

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

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        backend.Dispose();
    }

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

    sealed class BackendRequestRecorder : HttpMessageHandler, IForwarderHttpClientFactory
    {
        public HttpStatusCode StatusCode { get; set; }
        public string? Method { get; set; }
        public Uri? Uri { get; set; }
        public string? Body { get; set; }
        public string? MediaType { get; set; }

        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method.Method;
            Uri = request.RequestUri;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            MediaType = request.Content?.Headers.ContentType?.MediaType;
            return new(StatusCode)
            {
                Content = new StringContent("{\"id\":\"backend-response\"}", Encoding.UTF8, "application/json"),
            };
        }
    }
}
