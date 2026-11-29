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
    public async Task 認証済み利用者がプロジェクトを登録するとHTTPCreatedとプロジェクト名のJSONが返されます()
    {
        using var response = await 登録要求を送る(認証情報を用意する(), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        var name = json["name"];
        name.Should().NotBeNull();
        name.GetValue<string>().Should().Be("開発");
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

    async Task<HttpResponseMessage> 登録要求を送る(AuthenticationHeaderValue? authorization, string? origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/projects")
        {
            Content = JsonContent.Create(new { name = "開発" })
        };
        request.Headers.Authorization = authorization;
        if (origin is not null)
            request.Headers.Add("Sec-Fetch-Site", origin);
        return await Client.SendAsync(request, CancellationToken);
    }
}
