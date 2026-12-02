using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>記録開始の HTTP 応答と、認証・要求元により開始を拒否したときの保存状態を検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class StartTimeRecordEndpointTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>認証情報のない開始要求が 401 になり、記録が追加されないことを確かめます。</summary>
    [Fact]
    public async Task 未認証の利用者が記録の開始を要求するとHTTPUnauthorizedが返り認証済み利用者の保存先は空のままです()
    {
        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", authorization: null, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        保存先().All.Should().BeEmpty();
    }

    /// <summary>開始要求に対し、201 と新しい識別子・開始時刻・null の終了時刻を持つ JSON が返ることを確かめます。</summary>
    [Fact]
    public async Task 記録を開始するとHTTPCreatedと識別子と開始時刻とendedAtがnullのJSONが返されます()
    {
        TimeProvider.SetUtcNow(早い時刻);

        using var response = await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start");

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        var id = json["id"];
        id.Should().NotBeNull();
        id.GetValue<Guid>().Should().NotBe(Guid.Empty);
        var startedAt = json["startedAt"];
        startedAt.Should().NotBeNull();
        startedAt.GetValue<DateTimeOffset>().Should().Be(早い時刻);
        json.Should().ContainKey("endedAt");
        json["endedAt"].Should().BeNull();
    }

    /// <summary>認証済みでも同一オリジンを示さない要求は 403 になり、保存先が空のままであることを確かめます。</summary>
    /// <param name="secFetchSite">送信する Sec-Fetch-Site。null はヘッダーの欠落を表します。</param>
    [Theory]
    [MemberData(nameof(同一オリジンを示さないヘッダー値))]
    public async Task 認証済みでもSecFetchSiteが同一オリジンを示さない開始要求ではHTTPForbiddenが返り保存先は空のままです(string? secFetchSite)
    {
        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", 認証情報を用意する(), secFetchSite);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        保存先().All.Should().BeEmpty();
    }
}
