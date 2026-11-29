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
        await using var unconfiguredFactory =
            ConfiguredFactory.WithWebHostBuilder(
                builder => builder.ConfigureAppConfiguration(
                    (_, configuration) => configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["GOOGLE_CLIENT_ID"] = null
                        })));
        using var apiClient = unconfiguredFactory.CreateClient();

        using var response = await apiClient.GetAsync("/api/time-records", CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task 二人の利用者がそれぞれ記録を開始すると各自の一覧には本人の記録だけが含まれます()
    {
        var firstRecord = await 開始済みの記録を用意する(早い時刻, "first-user");
        var secondRecord = await 開始済みの記録を用意する(遅い時刻, "second-user");
        (await 記録一覧を取得する("first-user")).Should().Equal(firstRecord);
        (await 記録一覧を取得する("second-user")).Should().Equal(secondRecord);
    }

    [Fact]
    public async Task 記録の終了後に一覧を取得するとHTTPOKと終了済みの記録を含むJSON配列が返ります()
    {
        var recordId = await 終了済みの記録を用意する(早い時刻, 遅い時刻);

        using var response = await 認証済みの一覧要求を送る();
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken);
        body.Should().Equal(
            new TimeRecordResponse(recordId, 早い時刻, 遅い時刻));
    }

    async Task<Guid> 終了済みの記録を用意する(DateTimeOffset startedAt, DateTimeOffset endedAt)
    {
        var startedRecord = await 記録を開始して終了要求の時刻まで進める(startedAt, endedAt);
        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{startedRecord.Id}/end");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return startedRecord.Id;
    }
}
