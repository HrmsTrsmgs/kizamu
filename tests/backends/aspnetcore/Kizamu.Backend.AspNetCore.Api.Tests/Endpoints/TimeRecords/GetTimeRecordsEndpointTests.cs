using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

[Collection<TimeRecordEndpointTestCollection>]
public sealed class GetTimeRecordsEndpointTests(
    WebApplicationFactory<Program> factory,
    TimeRecordEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    [Theory]
    [InlineData("/api/time-records")]
    [InlineData("/api/time-records/")]
    public async Task 記録一覧のURLの末尾にスラッシュがあってもなくても未認証の要求にはHTTPUnauthorizedが返ります(string path)
    {
        using var response = await Client.GetAsync(path, CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GoogleクライアントIDが設定されていなくても未認証の記録一覧要求にはHTTPUnauthorizedが返ります()
    {
        await using var factoryWithoutClientId = クライアントID未設定のFactoryを用意する();
        using var apiClient = factoryWithoutClientId.CreateClient();

        using var response = await apiClient.GetAsync("/api/time-records", CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task 記録が保存済みの二人が一覧を要求すると各自の記録だけがJSON配列で返ります()
    {
        var firstRecord = 保存済みの記録を用意する(遅い時刻, user: "first-user");
        var endedRecord = 保存済みの記録を用意する(早い時刻, 遅い時刻, user: "first-user");
        var secondRecord = 保存済みの記録を用意する(早い時刻, user: "second-user");

        using var firstResponse = await 認証済みの一覧要求を送る("first-user");
        using var secondResponse = await 認証済みの一覧要求を送る("second-user");

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await firstResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken)).Should().Equal(
            new TimeRecordResponse(firstRecord.Id, 遅い時刻, null),
            new TimeRecordResponse(endedRecord.Id, 早い時刻, 遅い時刻));
        (await secondResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken)).Should().Equal(
            new TimeRecordResponse(secondRecord.Id, 早い時刻, null));
    }

    [Fact]
    public async Task 記録が保存されていない利用者の一覧要求にはHTTPOKと空のJSON配列が返ります()
    {
        using var response = await 認証済みの一覧要求を送る();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken)).Should().BeEmpty();
    }

    [Fact]
    public async Task 開始と終了のAPIに送った記録が一覧APIのJSONに終了済みの記録として残ります()
    {
        TimeProvider.SetUtcNow(早い時刻);
        using var startResponse = await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start");
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startedRecord = await startResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        startedRecord.Should().NotBeNull();

        TimeProvider.SetUtcNow(遅い時刻);
        using var endResponse = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{startedRecord.Id}/end");
        endResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var response = await 認証済みの一覧要求を送る();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken)).Should().Equal(
            new TimeRecordResponse(startedRecord.Id, startedRecord.StartedAt, 遅い時刻));
    }

    WebApplicationFactory<Program> クライアントID未設定のFactoryを用意する() =>
        ConfiguredFactory.WithWebHostBuilder(
            builder => builder.ConfigureAppConfiguration(
                (_, configuration) => configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["GOOGLE_CLIENT_ID"] = null
                    })));
}
