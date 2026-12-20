using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Frontend.Blazor.Server.Tests.Hosting;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>画面URLが起動HTMLを返し、画面で使うファイルを所定のメディアタイプで取得できることを検証します。</summary>
/// <param name="factory">画面配信サーバーのテストホストを生成する共有ファクトリー。</param>
public sealed class BlazorHostingTests(WebApplicationFactory<global::Program> factory)
    : IClassFixture<WebApplicationFactory<global::Program>>, IDisposable
{
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client = factory.CreateClient();

    /// <summary>画面のURLからBlazor画面の起動HTMLを取得できます。</summary>
    /// <param name="path">画面配信サーバーから起動 HTML を取得する相対要求パス。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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

    /// <summary>Blazorの読み込みを待たずに取得できる起動HTMLに、初回の待ち時間についての案内が含まれることを確認します。</summary>
    /// <returns>起動HTMLの取得と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task Blazorの本体を読み込む前に起動中で初回は時間がかかる可能性を案内します()
    {
        var html = await client.GetStringAsync("/", CancellationToken);

        html.Should().Contain("起動中です。初回は時間がかかる場合があります。");
    }

    /// <summary>Blazor画面で使うファイルを所定のメディアタイプで配信します。</summary>
    /// <param name="path">配信を確認する 静的ファイル の要求パス。</param>
    /// <param name="mediaType">配信された静的ファイルに期待する HTTP メディアタイプ。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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
