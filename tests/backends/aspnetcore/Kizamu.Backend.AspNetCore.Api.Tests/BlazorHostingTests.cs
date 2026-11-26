using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests;

using static Kizamu.TestSupport.TestCancellation;

public sealed class BlazorHostingTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    readonly HttpClient client = factory.CreateClient();

    [Theory]
    [InlineData("/")]
    [InlineData("/app.css")]
    [InlineData("/_framework/blazor.webassembly.js")]
    public async Task 業務APIサーバーにBlazorの画面や静的ファイルを要求するとHTTPNotFoundが返ります(string path)
    {
        using var response = await client.GetAsync(path, CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public void Dispose() => client.Dispose();
}
