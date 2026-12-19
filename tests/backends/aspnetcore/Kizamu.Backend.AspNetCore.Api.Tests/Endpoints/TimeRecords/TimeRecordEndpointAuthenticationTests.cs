using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

/// <summary>作業記録 API が受け付ける HTTP 認証方式を検証します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class TimeRecordEndpointAuthenticationTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>一覧取得に Basic 認証を使うと 401 が返ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task Basic認証で記録の一覧取得を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/time-records", authorization: new("Basic", "token"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
