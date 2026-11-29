using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

[Collection<TimeRecordEndpointTestCollection>]
public sealed class EndTimeRecordEndpointTests(
    WebApplicationFactory<Program> factory,
    TimeRecordEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    [Theory]
    [InlineData(false, Label = "認証情報なし")]
    [InlineData(true, Label = "期限切れの認証情報")]
    public async Task 有効な認証情報なしで記録の終了を要求するとHTTPUnauthorizedが返り所有者の記録は変わりません(
        bool 期限切れの認証情報を送る)
    {
        var startedRecord = 終了対象の記録を用意する(早い時刻, 遅い時刻);
        var authorization =
            期限切れの認証情報を送る
                ? 認証情報を用意する(expiresAt: DateTimeOffset.UtcNow.AddHours(-1))
                : null;

        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, $"/api/time-records/{startedRecord.Id}/end", authorization, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        保存先().CopyAll().Should().Equal(startedRecord);
    }

    [Fact]
    public async Task 別の利用者が記録の終了を要求するとHTTPNotFoundが返り所有者の記録は変わりません()
    {
        var startedRecord = 終了対象の記録を用意する(早い時刻, 遅い時刻, "first-user");

        using var response =
            await 同一オリジンの認証済みPOST要求を送る(
                $"/api/time-records/{startedRecord.Id}/end", user: "second-user");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        保存先("first-user").CopyAll().Should().Equal(startedRecord);
    }

    [Fact]
    public async Task 所有者が保存先にない記録の終了を要求するとHTTPNotFoundが返ります()
    {
        終了対象の記録を用意する(早い時刻, 遅い時刻);
        var 存在しないID = Guid.NewGuid();

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{存在しないID}/end");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task 記録を終了するとHTTPOKと終了した作業記録のJSONが返されます()
    {
        var startedRecord = 終了対象の記録を用意する(早い時刻, 遅い時刻);

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{startedRecord.Id}/end");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        body.Should().Be(new TimeRecordResponse(startedRecord.Id, 早い時刻, 遅い時刻));
    }

    [Fact]
    public async Task 終了済みの記録の終了を再び要求するとHTTPConflictが返り保存済みの記録は変わりません()
    {
        var 終了済みの記録 = 保存済みの記録を用意する(早い時刻, 遅い時刻);
        var 別の記録 = 保存済みの記録を用意する(早い時刻.AddMinutes(30));
        TimeProvider.SetUtcNow(遅い時刻.AddMinutes(30));

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{終了済みの記録.Id}/end");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        保存先().CopyAll().Should().Equal(終了済みの記録, 別の記録);
    }

    [Fact]
    public async Task 終了APIも同一オリジンでない要求にHTTPForbiddenを返し保存状態を変えません()
    {
        var startedRecord = 終了対象の記録を用意する(早い時刻, 遅い時刻);

        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, $"/api/time-records/{startedRecord.Id}/end", 認証情報を用意する(), "cross-site");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        保存先().CopyAll().Should().Equal(startedRecord);
    }
}
