using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

[Collection<TimeRecordEndpointTestCollection>]
public sealed class TimeRecordEndpointAuthenticationTests(
    WebApplicationFactory<Program> factory,
    TimeRecordEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    [Theory]
    [InlineData("GET", "/api/time-records")]
    [InlineData("POST", "/api/time-records/start")]
    public async Task Basic認証で記録の一覧取得や開始を要求するとHTTPUnauthorizedが返ります(string method, string path)
    {
        using var response =
            await HTTP要求を送る(
                new HttpMethod(method), path, authorization: new("Basic", "token"), secFetchSite: 同一オリジン);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
