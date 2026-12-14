using System.Net;
using System.Net.Http.Headers;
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

    /// <summary>他の利用者の要求を拒否した後も、本人の一覧JSONに元の識別子と名前が残ることを確かめます。</summary>
    /// <returns>両利用者の応答を確認するまでのタスク。</returns>
    [Fact(Skip = "06-HTTP-19 名前変更の所有者確認は未検証です。本人以外の要求を拒否するRedで解除します。")]
    public async Task 他の利用者の名前変更要求にはHTTPNotFoundを返し本人の一覧JSONの識別子と名前は変わりません()
    {
        using var 他の利用者の応答 = await 名前変更を要求する(認証情報を用意する("another-user"));

        他の利用者の応答.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var project = await 本人の一覧JSONからプロジェクトを取得する();
        (project["id"]?.GetValue<string>()).Should().Be(開発.Id);
        (project["name"]?.GetValue<string>()).Should().Be("開発");

        using var 本人の応答 = await 名前変更を要求する(認証情報を用意する());
        ((int)本人の応答.StatusCode).Should().BeInRange(200, 299);
    }

    /// <summary>認証情報のない名前変更要求を拒否し、本人の一覧JSONに元の識別子と名前が残ることを確かめます。</summary>
    /// <returns>名前変更の応答を確認するまでのタスク。</returns>
    [Fact(Skip = "06-認証-01 名前変更の認証は未検証です。未認証の変更を拒否するRedで解除します。")]
    public async Task 認証情報なしの名前変更要求にはHTTPUnauthorizedを返し本人の一覧JSONの識別子と名前は変わりません()
    {
        using var response = await 名前変更を要求する(authorization: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var project = await 本人の一覧JSONからプロジェクトを取得する();
        (project["id"]?.GetValue<string>()).Should().Be(開発.Id);
        (project["name"]?.GetValue<string>()).Should().Be("開発");
    }

    /// <summary>名前変更要求の直後に本人の一覧から登録済みの一件を読み取ります。</summary>
    /// <returns>一覧取得の成功を確認し、唯一のプロジェクトのJSONを返すタスク。</returns>
    async Task<JsonObject> 本人の一覧JSONからプロジェクトを取得する()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する(), 同一オリジン);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var projects = await response.Content.ReadFromJsonAsync<JsonObject[]>(CancellationToken);
        projects.Should().NotBeNull();
        return projects.Should().ContainSingle().Which;
    }

    /// <summary>保存済みの開発プロジェクトを製品開発に改名する要求を送ります。</summary>
    /// <param name="authorization">要求者の認証情報。null のときは認証情報を付けません。</param>
    /// <returns>呼び出し側で破棄する名前変更の応答を返すタスク。</returns>
    Task<HttpResponseMessage> 名前変更を要求する(AuthenticationHeaderValue? authorization) =>
        HTTP要求を送る(
            HttpMethod.Patch, $"/api/projects/{開発.Id}", authorization, 同一オリジン,
            JsonContent.Create(new { name = "製品開発" }));
}
