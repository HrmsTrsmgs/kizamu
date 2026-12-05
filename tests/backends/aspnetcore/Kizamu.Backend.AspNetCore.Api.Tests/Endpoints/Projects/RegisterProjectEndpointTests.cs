using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>プロジェクトの登録の HTTP 応答、要求元の制約と一覧への接続を検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class RegisterProjectEndpointTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : AuthenticatedEndpointTestBase(factory, signingKey)
{
    /// <summary>有効な認証情報と同一オリジンの POST に対し、201 と識別子と登録した名前を含むJSONが返ることを確かめます。</summary>
    [Fact]
    public async Task 認証済み利用者がプロジェクトを登録するとHTTPCreatedと識別子と名前を含むJSONが返ります()
    {
        using var response = await 登録要求を送る(認証情報を用意する(), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        json.Select(it => it.Key).Should().BeEquivalentTo("id", "name");
        var name = json["name"];
        name.Should().NotBeNull();
        name.GetValue<string>().Should().Be("開発");
        var id = json["id"];
        id.Should().NotBeNull();
        id.GetValue<string>().Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>実際の登録経路に保存したプロジェクトが、同じ利用者の一覧経路にも届くことを確かめます。</summary>
    [Fact]
    public async Task 認証済み利用者が登録したプロジェクトは同じ利用者の一覧APIで取得できます()
    {
        var authorization = 認証情報を用意する("first-user");
        using var registered = await 登録要求を送る(authorization, 同一オリジン, "開発");
        registered.StatusCode.Should().Be(HttpStatusCode.Created);
        var project = await registered.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        project.Should().NotBeNull();
        var id = project["id"];
        id.Should().NotBeNull();
        id.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        var name = project["name"];
        name.Should().NotBeNull();
        name.GetValue<string>().Should().Be("開発");

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", authorization, 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonArray>(CancellationToken);
        json.Should().NotBeNull();
        var listed = json.Should().ContainSingle().Which;
        listed.Should().NotBeNull();
        var listedId = listed["id"];
        listedId.Should().NotBeNull();
        listedId.GetValue<string>().Should().Be(id.GetValue<string>());
        var listedName = listed["name"];
        listedName.Should().NotBeNull();
        listedName.GetValue<string>().Should().Be(name.GetValue<string>());
    }

    /// <summary>同一オリジンの登録要求でも、認証ヘッダーを省くと 401 になることを確かめます。</summary>
    [Fact]
    public async Task 認証情報なしでプロジェクト登録を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await 登録要求を送る(null, 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>無効な Bearer トークンによる登録要求が 401 になることを確かめます。</summary>
    [Fact]
    public async Task 無効なBearer認証情報でプロジェクト登録を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await 登録要求を送る(new("Bearer", "invalid"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>認証済みの登録要求でも、同一オリジンを示すヘッダーがなければ 403 になることを確かめます。</summary>
    /// <param name="origin">Sec-Fetch-Site の値。null の場合はヘッダーを省きます。</param>
    [Theory]
    [MemberData(nameof(同一オリジンを示さないヘッダー値))]
    public async Task 同一オリジンを示さずにプロジェクト登録を要求するとHTTPForbiddenが返ります(string? origin)
    {
        using var response = await 登録要求を送る(認証情報を用意する(), origin);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>指定した認証情報・要求元・名前で登録を要求し、検証用の HTTP 応答を返します。</summary>
    Task<HttpResponseMessage> 登録要求を送る(AuthenticationHeaderValue? authorization, string? origin, string name = "開発") =>
        HTTP要求を送る(HttpMethod.Post, "/api/projects", authorization, origin, JsonContent.Create(new { name }));
}
