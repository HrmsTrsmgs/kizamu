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

    /// <summary>二人の保存先を直接用意し、一方の一覧に本人の識別子と名前だけが含まれることを確かめます。</summary>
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

    /// <summary>一覧は保存順で各要素の名前と識別子を返し、識別子がなければ id を JSON の null として返すことを確かめます。</summary>
    [Fact]
    public async Task プロジェクト一覧は保存順の名前と識別子をJSONで返し識別子がなければidはnullになります()
    {
        Arrange保存済みのプロジェクト("first-user", new Project("review", "second-project"));
        Arrange保存済みのプロジェクト("first-user", new Project("development"));

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する("first-user"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonArray>(CancellationToken);
        json.Should().NotBeNull();
        var expected = JsonNode.Parse("""[{"id":"second-project","name":"review"},{"id":null,"name":"development"}]""");
        JsonNode.DeepEquals(json, expected).Should().BeTrue("保存順、名前、識別子の値とキーの有無が一致するため");
    }

    /// <summary>登録用のHTTP要求を経由せず、指定利用者の保存済みプロジェクトを用意します。</summary>
    void Arrange保存済みのプロジェクト(string user, Project project) =>
        ConfiguredFactory.Services.GetRequiredService<IUserProjectRepositoryProvider>().For(new User(user)).Add(project);
}
