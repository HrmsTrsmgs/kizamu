using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

[Collection<TimeRecordEndpointTestCollection>]
public sealed class StartTimeRecordEndpointTests(
    WebApplicationFactory<Program> factory,
    TimeRecordEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    [Fact]
    public async Task 未認証の利用者が記録の開始を要求するとHTTPUnauthorizedが返り認証済み利用者の一覧は空のままです()
    {
        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", authorization: null, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await 記録一覧を取得する()).Should().BeEmpty();
    }

    [Fact]
    public async Task 記録を開始するとHTTPCreatedと作業記録のJSONが返されます()
    {
        TimeProvider.SetUtcNow(早い時刻);

        using var response = await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start");
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        body.Should().NotBeNull();
        body.Id.Should().NotBe(Guid.Empty);
        body.StartedAt.Should().Be(早い時刻);
        body.EndedAt.Should().BeNull();
    }

    [Fact]
    public async Task 記録の開始応答のJSONには終了時刻を表すendedAtがnullで含まれます()
    {
        using var response = await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start");

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        json.Should().ContainKey("endedAt");
        json["endedAt"].Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(同一オリジンを示さないヘッダー値))]
    public async Task 認証済みでもSecFetchSiteが同一オリジンを示さない開始要求ではHTTPForbiddenが返り一覧は空のままです(string? secFetchSite)
    {
        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", 認証情報を用意する(), secFetchSite);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await 記録一覧を取得する()).Should().BeEmpty();
    }
}
