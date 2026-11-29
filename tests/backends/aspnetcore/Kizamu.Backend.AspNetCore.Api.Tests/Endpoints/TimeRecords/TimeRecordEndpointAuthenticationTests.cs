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
    [Fact]
    public async Task Basic認証で記録の一覧取得を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/time-records", authorization: new("Basic", "token"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
