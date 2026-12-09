using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>業務 API と Blazor の配信先が分かれていることを、画面と静的ファイルへの要求で検証します。</summary>
/// <param name="factory">業務 API のテストホスト。</param>
public sealed class BlazorHostingTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    /// <summary>業務 API のホストを宛先とする HTTP クライアントです。</summary>
    readonly HttpClient client = factory.CreateClient();

    /// <summary>画面、CSS、Blazor の起動スクリプトを業務 API に要求すると、それぞれ 404 になることを確かめます。</summary>
    /// <param name="path">画面または静的ファイルの要求パス。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData("/")]
    [InlineData("/app.css")]
    [InlineData("/_framework/blazor.webassembly.js")]
    public async Task 業務APIサーバーにBlazorの画面や静的ファイルを要求するとHTTPNotFoundが返ります(string path)
    {
        using var response = await client.GetAsync(path, CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>このケースで作成した HTTP クライアントを解放します。</summary>
    public void Dispose() => client.Dispose();
}
