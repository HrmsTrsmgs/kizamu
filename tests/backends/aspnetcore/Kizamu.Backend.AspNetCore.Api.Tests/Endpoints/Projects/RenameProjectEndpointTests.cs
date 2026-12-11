using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>プロジェクト名の変更が一覧へ反映されることを検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class RenameProjectEndpointTests : ProjectEndpointTestBase
{
    /// <summary>既定の利用者の保存先に用意する通常のプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "first-project");

    /// <summary>既定の利用者がプロジェクトを一件保存している状態のテストホストを用意します。</summary>
    /// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
    /// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
    public RenameProjectEndpointTests(WebApplicationFactory<Program> factory, SigningKeyFixture signingKey)
        : base(factory, signingKey) =>
        Arrange保存済みのプロジェクト(既定の利用者, 開発);

    /// <summary>本人が同一オリジンの PATCH でプロジェクト名を変更すると、本人の一覧APIで同じ識別子のプロジェクトが新しい名前になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証済み利用者がプロジェクト名を変更すると同じ利用者の一覧APIでは同じ識別子の名前が変わります()
    {
        using var renamed = await HTTP要求を送る(
            HttpMethod.Patch, $"/api/projects/{開発.Id}", 認証情報を用意する(), 同一オリジン,
            JsonContent.Create(new { name = "製品開発" }));
        ((int)renamed.StatusCode).Should().BeInRange(200, 299);

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する(), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonArray>(CancellationToken);
        json.Should().NotBeNull();
        var project = json.Should().ContainSingle().Which;
        (project?["id"]?.GetValue<string>()).Should().Be(開発.Id);
        (project?["name"]?.GetValue<string>()).Should().Be("製品開発");
    }
}
