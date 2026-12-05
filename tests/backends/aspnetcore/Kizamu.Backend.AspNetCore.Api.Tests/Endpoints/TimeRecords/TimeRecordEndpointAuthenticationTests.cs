using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

/// <summary>作業記録 API が受け付ける HTTP 認証方式を検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class TimeRecordEndpointAuthenticationTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>一覧取得に Basic 認証を使うと 401 が返ることを確かめます。</summary>
    [Fact]
    public async Task Basic認証で記録の一覧取得を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/time-records", authorization: new("Basic", "token"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
