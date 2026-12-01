using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

[Collection<TimeRecordEndpointTestCollection>]
public sealed class StartTimeRecordEndpointTests(
    WebApplicationFactory<Program> factory,
    TimeRecordEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    [Fact]
    public async Task 未認証の利用者が記録の開始を要求するとHTTPUnauthorizedが返り認証済み利用者の保存先は空のままです()
    {
        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", authorization: null, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        保存先().All.Should().BeEmpty();
    }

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

    /// <summary>本人のプロジェクトを指定した記録開始の応答に、その識別子が含まれることを確認します。</summary>
    [Fact]
    public async Task 本人のプロジェクトを指定して開始すると記録の所属をJSONで返します()
    {
        var projectId = プロジェクトを用意する("開発");

        using var response = await プロジェクトを指定した開始要求を送る(projectId);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        (json?["projectId"]?.GetValue<string>()).Should().Be(projectId);
    }

    /// <summary>他の利用者のプロジェクトを指定した記録開始が404になることを確認します。</summary>
    [Fact]
    public async Task 他の利用者のプロジェクトを指定して開始するとHTTPNotFoundを返します()
    {
        var projectId = プロジェクトを用意する("開発", "another-user");

        using var response = await プロジェクトを指定した開始要求を送る(projectId);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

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

    /// <summary>指定した利用者の保存先にプロジェクトを登録します。</summary>
    string プロジェクトを用意する(string name, string user = GoogleIdTokenFixture.DefaultSubject) =>
        ConfiguredFactory.Services.GetRequiredService<ProjectOperationsFactory>()
            .For(new(user)).Register(name).Id;

    /// <summary>指定されたプロジェクトを記録先とする認証済みの開始要求を送ります。</summary>
    async Task<HttpResponseMessage> プロジェクトを指定した開始要求を送る(string projectId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/time-records/start")
        {
            Content = JsonContent.Create(new { projectId }),
        };
        request.Headers.Authorization = 認証情報を用意する();
        request.Headers.Add("Sec-Fetch-Site", 同一オリジン);
        return await Client.SendAsync(request, CancellationToken);
    }
}
