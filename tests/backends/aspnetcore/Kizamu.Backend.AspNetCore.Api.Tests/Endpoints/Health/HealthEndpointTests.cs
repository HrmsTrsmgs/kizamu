using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Health;

using static Kizamu.TestSupport.TestCancellation;

public sealed class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task 業務APIのヘルスチェックはHTTPOKと状態値okを返します()
    {
        using var response = await client.GetAsync("/api/health", CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>(CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().NotBeNull();
        body.Status.Should().Be("ok");
    }

    public void Dispose() => client.Dispose();

    sealed record HealthResponse(string Status);
}
