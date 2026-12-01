using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>プロジェクトの登録と一覧の HTTP 応答、利用者ごとの分離、要求元の制約を検証します。</summary>
[Collection<TimeRecordEndpointTestCollection>]
public sealed class RegisterProjectEndpointTests(
    WebApplicationFactory<Program> factory,
    TimeRecordEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>有効な認証情報と同一オリジンの POST に対し、201 と登録した名前が返ることを確かめます。</summary>
    [Fact]
    public async Task 認証済み利用者が登録したプロジェクトの識別子と名前をHTTPCreatedで返します()
    {
        using var response = await 登録要求を送る(認証情報を用意する(), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        var name = json["name"];
        name.Should().NotBeNull();
        name.GetValue<string>().Should().Be("開発");
        (json["id"]?.GetValue<string>()).Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>二人が別々の名前を登録したあと、一方の一覧に本人の名前だけが含まれることを確かめます。</summary>
    [Fact]
    public async Task プロジェクトを登録した利用者が一覧を要求すると本人が登録したプロジェクトだけがJSON配列で返ります()
    {
        await プロジェクトを登録する("first-user", "開発");
        await プロジェクトを登録する("second-user", "調査");

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する("first-user"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonArray>(CancellationToken);
        json.Should().NotBeNull();
        var project = json.Should().ContainSingle().Which;
        (project?["name"]?.GetValue<string>()).Should().Be("開発");
        (project?["id"]?.GetValue<string>()).Should().NotBeNullOrWhiteSpace();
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

    /// <summary>利用者の認証情報で指定名の登録を完了させ、一覧に含まれる前提を作ります。</summary>
    async Task プロジェクトを登録する(string user, string name)
    {
        using var response = await 登録要求を送る(認証情報を用意する(user), 同一オリジン, name);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    /// <summary>指定した認証情報・要求元・名前で登録を要求し、検証用の HTTP 応答を返します。</summary>
    async Task<HttpResponseMessage> 登録要求を送る(AuthenticationHeaderValue? authorization, string? origin, string name = "開発")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/projects")
        {
            Content = JsonContent.Create(new { name })
        };
        request.Headers.Authorization = authorization;
        if (origin is not null)
            request.Headers.Add("Sec-Fetch-Site", origin);
        return await Client.SendAsync(request, CancellationToken);
    }
}
