using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Frontend.Blazor.Server.Tests.Hosting;

using static Kizamu.TestSupport.TestCancellation;

public sealed class BlazorHostingTests(WebApplicationFactory<global::Program> factory)
    : IClassFixture<WebApplicationFactory<global::Program>>, IDisposable
{
    readonly HttpClient client = factory.CreateClient();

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

    [Theory]
    [InlineData("/app.css", "text/css")]
    [InlineData("/render-google-button.js", "text/javascript")]
    [InlineData("/google-sign-in.js", "text/javascript")]
    [InlineData("/_framework/blazor.webassembly.js", "text/javascript")]
    public async Task Blazor画面のCSSと起動スクリプトをそれぞれのメディアタイプで配信します(string path, string mediaType)
    {
        using var response = await client.GetAsync(path, CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (response.Content.Headers.ContentType?.MediaType).Should().Be(mediaType);
    }

    public void Dispose() => client.Dispose();
}
