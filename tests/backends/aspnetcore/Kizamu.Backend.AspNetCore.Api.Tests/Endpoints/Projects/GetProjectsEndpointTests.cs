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
    /// <summary>二人の保存先を直接用意し、一方の一覧に本人の識別子と名前だけが含まれることを確かめます。</summary>
    [Fact]
    public async Task プロジェクトを登録した利用者が一覧を要求すると本人が登録したプロジェクトだけがJSON配列で返ります()
    {
        保存先("first-user").Add(new Project("開発", "first-project"));
        保存先("second-user").Add(new Project("調査", "second-project"));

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
    public async Task プロジェクト一覧を保存順で返し識別子がない項目ではidがnullになります()
    {
        保存先("first-user").Add(new Project("review", "second-project"));
        保存先("first-user").Add(new Project("development"));

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する("first-user"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonArray>(CancellationToken);
        json.Should().NotBeNull();
        json.ToJsonString().Should().Be("""[{"id":"second-project","name":"review"},{"id":null,"name":"development"}]""");
    }

    /// <summary>指定利用者のプロジェクトを、登録要求を経由せず直接準備するための保存先です。</summary>
    IProjectRepository 保存先(string user) =>
        ConfiguredFactory.Services.GetRequiredService<IUserProjectRepositoryProvider>().For(new User(user));
}
