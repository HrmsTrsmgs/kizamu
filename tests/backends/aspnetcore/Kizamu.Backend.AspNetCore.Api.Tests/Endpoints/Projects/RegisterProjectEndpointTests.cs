using System.Net;
using System.Net.Http.Json;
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
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/projects")
        {
            Content = JsonContent.Create(new { name = "開発" })
        };
        request.Headers.Authorization = 認証情報を用意する();
        request.Headers.Add("Sec-Fetch-Site", 同一オリジン);

        using var response = await Client.SendAsync(request, CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        var name = json["name"];
        name.Should().NotBeNull();
        name.GetValue<string>().Should().Be("開発");
    }
}
