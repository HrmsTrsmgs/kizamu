using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

[Collection<TimeRecordEndpointTestCollection>]
public sealed class EndTimeRecordEndpointTests(WebApplicationFactory<Program> factory, TimeRecordEndpointTestBase.SigningKey signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    [Theory]
    [InlineData(false, Label = "認証情報なし")]
    [InlineData(true, Label = "期限切れの認証情報")]
    public async Task 有効な認証情報なしで記録の終了を要求するとHTTPUnauthorizedが返り所有者の一覧には開始時の記録が残ります(
        bool 期限切れの認証情報を送る)
    {
        var startedRecord = await 記録を開始して終了要求の時刻まで進める(早い時刻, 遅い時刻);
        var authorization = 期限切れの認証情報を送る
            ? 認証情報を用意する(expiresAt: DateTimeOffset.UtcNow.AddHours(-1))
            : null;

        using var response = await HTTP要求を送る(
            HttpMethod.Post, $"/api/time-records/{startedRecord.Id}/end", authorization, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        startedRecord.EndedAt.Should().BeNull();
        (await 記録一覧を取得する()).Should().Equal(startedRecord);
    }

    [Fact]
    public async Task 別の利用者が記録の終了を要求するとHTTPNotFoundが返り所有者の一覧には元の記録が残ります()
    {
        var startedRecord = await 記録を開始して終了要求の時刻まで進める(早い時刻, 遅い時刻, "first-user");

        using var response = await 同一オリジンの認証済みPOST要求を送る(
            $"/api/time-records/{startedRecord.Id}/end", user: "second-user");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await 記録一覧を取得する("first-user")).Should().Equal(startedRecord);
    }

    [Fact]
    public async Task 所有者が保存先にない記録の終了を要求するとHTTPNotFoundが返ります()
    {
        await using var factoryWithEmptyEndState = 終了処理専用の空の保存先を持つAPIを構成する();
        using var apiClient = factoryWithEmptyEndState.CreateClient();
        var startedRecord = await 開始済みの記録を用意する(早い時刻, apiClient: apiClient);
        TimeProvider.SetUtcNow(遅い時刻);

        using var response = await 同一オリジンの認証済みPOST要求を送る(
            $"/api/time-records/{startedRecord.Id}/end", apiClient: apiClient);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task 記録を終了するとHTTPOKと終了した作業記録のJSONが返されます()
    {
        var startedRecord = await 記録を開始して終了要求の時刻まで進める(早い時刻, 遅い時刻);

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{startedRecord.Id}/end");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        body.Should().NotBeNull();
        body.Id.Should().Be(startedRecord.Id);
        body.StartedAt.Should().Be(早い時刻);
        body.EndedAt.Should().Be(遅い時刻);
    }

    [Theory]
    [MemberData(nameof(同一オリジンを示さないヘッダー値))]
    public async Task 認証済みでもSecFetchSiteが同一オリジンを示さない終了要求ではHTTPForbiddenが返り一覧の記録は開始時のままです(string? secFetchSite)
    {
        var startedRecord = await 記録を開始して終了要求の時刻まで進める(早い時刻, 遅い時刻);

        using var response = await HTTP要求を送る(
            HttpMethod.Post, $"/api/time-records/{startedRecord.Id}/end", 認証情報を用意する(), secFetchSite);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await 記録一覧を取得する()).Should().Equal(startedRecord);
    }

    WebApplicationFactory<Program> 終了処理専用の空の保存先を持つAPIを構成する() =>
        ConfiguredFactory.WithWebHostBuilder(
            builder => builder.ConfigureServices(
                services => services.Replace(
                    ServiceDescriptor.Singleton<IUserTimeRecordStore>(new 終了時に空の保存先を返す保存先一覧()))));

    sealed class 終了時に空の保存先を返す保存先一覧 : IUserTimeRecordStore
    {
        readonly InMemoryTimeRecordState 開始時の保存先 = new();
        readonly InMemoryTimeRecordState 終了時の保存先 = new();

        public ITimeRecordState GetOrCreate(User user) => 開始時の保存先;

        public ITimeRecordState Find(User user) => 終了時の保存先;
    }
}
