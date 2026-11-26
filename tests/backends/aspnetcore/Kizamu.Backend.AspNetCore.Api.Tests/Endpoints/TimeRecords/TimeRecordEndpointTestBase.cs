using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

public abstract class TimeRecordEndpointTestBase : IDisposable
{
    protected const string 同一オリジン = "same-origin";
    const string 既定の利用者 = "google-user";

    protected static readonly DateTimeOffset 早い時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    protected static readonly DateTimeOffset 遅い時刻 = new(2026, 8, 1, 11, 0, 0, TimeSpan.Zero);

    readonly SigningKey signingKey;
    readonly HttpClient publicKeyClient;

    protected FakeTimeProvider TimeProvider { get; }
    protected WebApplicationFactory<Program> ConfiguredFactory { get; }
    protected HttpClient Client { get; }

    protected TimeRecordEndpointTestBase(WebApplicationFactory<Program> factory, SigningKey signingKey)
    {
        this.signingKey = signingKey;
        publicKeyClient = signingKey.CreatePublicKeyClient();
        TimeProvider = new FakeTimeProvider();
        ConfiguredFactory =
            factory.WithWebHostBuilder(
                builder => builder.UseSetting("GOOGLE_CLIENT_ID", "kizamu-client")
                    .ConfigureServices(
                        services =>
                        {
                            services.AddSingleton<TimeProvider>(TimeProvider);
                            services.AddSingleton(publicKeyClient);
                        }));
        Client = ConfiguredFactory.CreateClient();
    }

    public static TheoryData<string?> 同一オリジンを示さないヘッダー値 => ["same-site", "cross-site", "none", "unknown", (string?)null];

    protected async Task<TimeRecordResponse[]?> 記録一覧を取得する(string user = 既定の利用者)
    {
        using var response = await 認証済みの一覧要求を送る(user);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken);
    }

    protected Task<HttpResponseMessage> 認証済みの一覧要求を送る(string user = 既定の利用者) =>
        HTTP要求を送る(HttpMethod.Get, "/api/time-records", 認証情報を用意する(user));

    protected AuthenticationHeaderValue 認証情報を用意する(string user = 既定の利用者, DateTimeOffset? expiresAt = null)
    {
        var now = DateTimeOffset.UtcNow;
        return new AuthenticationHeaderValue(
            "Bearer",
            signingKey.CreateToken(
                new
                {
                    iss = "https://accounts.google.com",
                    aud = "kizamu-client",
                    sub = user,
                    iat = now.AddHours(-2).ToUnixTimeSeconds(),
                    exp = (expiresAt ?? now.AddHours(1)).ToUnixTimeSeconds()
                }));
    }

    protected Task<HttpResponseMessage> 同一オリジンの認証済みPOST要求を送る(
        string requestUri, string user = 既定の利用者, HttpClient? apiClient = null) =>
        HTTP要求を送る(HttpMethod.Post, requestUri, 認証情報を用意する(user), 同一オリジン, apiClient);

    protected async Task<HttpResponseMessage> HTTP要求を送る(
        HttpMethod method, string requestUri, AuthenticationHeaderValue? authorization,
        string? secFetchSite = null, HttpClient? apiClient = null)
    {
        using var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Authorization = authorization;
        if (secFetchSite is not null)
            request.Headers.Add("Sec-Fetch-Site", secFetchSite);
        return await (apiClient ?? Client).SendAsync(request, CancellationToken);
    }

    protected async Task<TimeRecordResponse> 開始済みの記録を用意する(
        DateTimeOffset startedAt, string user = 既定の利用者, HttpClient? apiClient = null)
    {
        TimeProvider.SetUtcNow(startedAt);
        using var response = await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start", user, apiClient);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        body.Should().NotBeNull();
        return body;
    }

    protected async Task<TimeRecordResponse> 記録を開始して終了要求の時刻まで進める(
        DateTimeOffset startedAt, DateTimeOffset endRequestedAt, string user = 既定の利用者)
    {
        var startedRecord = await 開始済みの記録を用意する(startedAt, user);
        TimeProvider.SetUtcNow(endRequestedAt);
        return startedRecord;
    }

    public void Dispose()
    {
        Client.Dispose();
        ConfiguredFactory.Dispose();
        publicKeyClient.Dispose();
        GC.SuppressFinalize(this);
    }

    public sealed class SigningKey() : GoogleIdTokenFixture("endpoint-test-key") { }

    protected sealed record TimeRecordResponse(
        Guid Id,
        DateTimeOffset StartedAt,
        DateTimeOffset? EndedAt);
}

// Googleのトークン検証が公開鍵をキャッシュするため、記録APIのテストクラスで同じ署名鍵を使います。
[CollectionDefinition]
public sealed class TimeRecordEndpointTestCollection :
    ICollectionFixture<WebApplicationFactory<Program>>, ICollectionFixture<TimeRecordEndpointTestBase.SigningKey>;
