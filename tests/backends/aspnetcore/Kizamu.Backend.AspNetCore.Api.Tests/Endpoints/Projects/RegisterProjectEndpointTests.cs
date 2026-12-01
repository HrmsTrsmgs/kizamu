using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

using static Kizamu.TestSupport.TestCancellation;

[Collection<TimeRecordEndpointTestCollection>]
public sealed class RegisterProjectEndpointTests(
    WebApplicationFactory<Program> factory,
    TimeRecordEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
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

    [Fact]
    public async Task 認証情報なしでプロジェクト登録を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await 登録要求を送る(null, 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task 無効なBearer認証情報でプロジェクト登録を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await 登録要求を送る(new("Bearer", "invalid"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(同一オリジンを示さないヘッダー値))]
    public async Task 同一オリジンを示さずにプロジェクト登録を要求するとHTTPForbiddenが返ります(string? origin)
    {
        using var response = await 登録要求を送る(認証情報を用意する(), origin);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    async Task プロジェクトを登録する(string user, string name)
    {
        using var response = await 登録要求を送る(認証情報を用意する(user), 同一オリジン, name);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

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
