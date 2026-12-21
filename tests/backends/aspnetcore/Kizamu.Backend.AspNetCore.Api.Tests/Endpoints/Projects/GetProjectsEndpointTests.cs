using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>プロジェクト一覧の認証と、本人の保存済みプロジェクトの JSON 応答を検証します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class GetProjectsEndpointTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : AuthenticatedEndpointTestBase(factory, signingKey)
{
    /// <summary>本人の保存先に用意する通常のプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "first-project");
    /// <summary>別の利用者の保存先に用意する通常のプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "second-project");

    /// <summary>異なる利用者がプロジェクトを保存していても、一覧要求者本人のプロジェクトの識別子と名前だけがJSONで返ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクトを登録した利用者が一覧を要求すると本人が登録したプロジェクトだけがJSON配列で返ります()
    {
        Arrange保存済みのプロジェクト("first-user", 開発);
        Arrange保存済みのプロジェクト("second-user", 調査);

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する("first-user"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonArray>(CancellationToken);
        json.Should().NotBeNull();
        var project = json.Should().ContainSingle().Which;
        (project?["name"]?.GetValue<string>()).Should().Be("開発");
        (project?["id"]?.GetValue<string>()).Should().Be("first-project");
    }

    /// <summary>一覧は保存順で各プロジェクトの名前と識別子を返します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 複数のプロジェクトを保存すると一覧には保存順の名前と識別子が返ります()
    {
        Arrange保存済みのプロジェクト("first-user", new Project("review", "second-project"));
        Arrange保存済みのプロジェクト("first-user", new Project("development", "first-project"));

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する("first-user"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonArray>(CancellationToken);
        json.Should().NotBeNull();
        var expected = JsonNode.Parse("""[{"id":"second-project","name":"review"},{"id":"first-project","name":"development"}]""");
        JsonNode.DeepEquals(json, expected).Should().BeTrue("保存順、名前、識別子の値とキーの有無が一致するため");
    }

    /// <summary>保存済みプロジェクトに識別子がない場合、一覧要求がHTTP 500になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 識別子のない保存済みプロジェクトがあると一覧要求にはHTTPInternalServerErrorが返ります()
    {
        Arrange保存済みのプロジェクト("first-user", new Project("review", "second-project"));
        Arrange保存済みのプロジェクト("first-user", new Project("development"));

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する("first-user"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    /// <summary>指定利用者の保存済みプロジェクトを用意します。</summary>
    /// <param name="user">用意したプロジェクトの所有者となる利用者識別子。</param>
    /// <param name="project">保存済みとして用意するプロジェクト。</param>
    void Arrange保存済みのプロジェクト(string user, Project project) =>
        ConfiguredFactory.Services.GetRequiredService<IUserProjectRepositoryProvider>().For(new User(user)).Add(project);
}
