using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Frontend.Blazor.Server.Tests.Hosting;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>画面URLが起動HTMLを返し、画面で使うファイルを所定のメディアタイプで取得できることを検証します。</summary>
public sealed class BlazorHostingTests(WebApplicationFactory<global::Program> factory)
    : IClassFixture<WebApplicationFactory<global::Program>>, IDisposable
{
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client = factory.CreateClient();

    /// <summary>画面のURLからBlazor画面の起動HTMLを取得できます。</summary>
    [Theory]
    [InlineData("/")]
    [InlineData("/projects/sample")]
    public async Task 画面のURLからBlazor画面の起動HTMLを取得できます(string path)
    {
        using var response = await client.GetAsync(path, CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("text/html");
        (await response.Content.ReadAsStringAsync(CancellationToken)).Should().Contain("_framework/blazor.webassembly.js");
    }

    /// <summary>Blazor画面で使うファイルを所定のメディアタイプで配信します。</summary>
    [Theory]
    [InlineData("/app.css", "text/css")]
    [InlineData("/render-google-button.js", "text/javascript")]
    [InlineData("/google-sign-in.js", "text/javascript")]
    [InlineData("/_framework/blazor.webassembly.js", "text/javascript")]
    [InlineData("/templates/KizamuData.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task Blazor画面で使うファイルを所定のメディアタイプで配信します(string path, string mediaType)
    {
        using var response = await client.GetAsync(path, CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (response.Content.Headers.ContentType?.MediaType).Should().Be(mediaType);
    }

    /// <summary>このテストケースが所有するHTTPクライアントを解放します。</summary>
    public void Dispose() => client.Dispose();
}
