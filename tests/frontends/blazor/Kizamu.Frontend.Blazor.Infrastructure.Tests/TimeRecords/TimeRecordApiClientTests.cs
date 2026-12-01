using System.Collections.Immutable;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.TimeRecords;

public sealed class TimeRecordApiClientTests : IDisposable
{
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    static readonly Guid 別の記録ID = Guid.Parse("019cdeac-b600-7000-8000-000000000002");
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    static readonly DateTimeOffset 終了時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
    readonly TimeRecord 終了対象の記録 = new(記録ID, 開始時刻, null);
    readonly TimeRecordJson 開始した記録 = new(記録ID, 開始時刻, null);
    readonly TimeRecordJson 終了した記録 = new(記録ID, 開始時刻, 終了時刻);
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    readonly HttpClient client;
    readonly TimeRecordApiClient tested;

    public TimeRecordApiClientTests()
    {
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        tested = new(client, "id-token");
    }

    [Fact]
    public async Task 作業記録一覧の取得には一覧APIへGET要求を送ります()
    {
        handler.RespondWithJson<TimeRecordJson[]>([]);

        await tested.GetTimeRecordsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer id-token", Times.Once());
    }

    [Fact]
    public async Task 記録一覧APIのJSONに並んだ順に作業記録が返ります()
    {
        TimeRecordJson[] 記録 = [開始した記録, new(別の記録ID, 開始時刻, 終了時刻)];
        handler.RespondWithJson(記録);

        ImmutableArray<TimeRecord> 受信した記録 = await tested.GetTimeRecordsAsync();

        受信した記録.Should().BeEquivalentTo(記録, it => it.WithStrictOrdering());
    }

    [Fact]
    public async Task 記録一覧APIの成功応答JSONに終了時刻がない記録があるとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new[] { new { id = 記録ID, startedAt = 開始時刻 } });

        var 操作 = () => tested.GetTimeRecordsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    [Fact]
    public async Task 作業記録の開始には記録開始APIへPOST要求を送ります()
    {
        handler.RespondWithJson(開始した記録);

        await tested.StartTimeRecordAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, "/api/time-records/start", "Bearer id-token", Times.Once());
    }

    [Fact]
    public async Task 記録開始APIのJSON応答を作業記録へ変換します()
    {
        handler.RespondWithJson(開始した記録);

        TimeRecord 受信した記録 = await tested.StartTimeRecordAsync();

        受信した記録.Should().BeEquivalentTo(開始した記録);
    }

    [Fact]
    public async Task 記録開始APIの成功応答JSONに開始時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, endedAt = (DateTimeOffset?)null }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    [Fact]
    public async Task 記録開始APIの成功応答JSONに記録IDがないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { startedAt = 開始時刻, endedAt = (DateTimeOffset?)null }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    [Fact]
    public async Task 記録開始APIの成功応答JSONに終了時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻 }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    [Fact]
    public async Task 作業記録の終了には指定した記録IDの終了APIへPOST要求を送ります()
    {
        handler.RespondWithJson(終了した記録);

        await tested.EndTimeRecordAsync(終了対象の記録);

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, $"/api/time-records/{記録ID}/end", "Bearer id-token", Times.Once());
    }

    [Fact]
    public async Task 記録終了APIのJSON応答を作業記録へ変換します()
    {
        handler.RespondWithJson(終了した記録);

        TimeRecord 受信した記録 = await tested.EndTimeRecordAsync(終了対象の記録);

        受信した記録.Should().BeEquivalentTo(終了した記録);
    }

    [Fact]
    public async Task 記録終了APIのJSON応答が指定と異なる記録IDを返すとInvalidDataExceptionが発生します()
    {
        handler.RespondWithJson(終了した記録 with { Id = 別の記録ID });

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    [Fact]
    public async Task 記録終了APIのJSON応答で終了時刻がnullだとInvalidDataExceptionが発生します()
    {
        handler.RespondWithJson(開始した記録);

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    [Fact]
    public async Task 記録終了APIのJSON応答に終了時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻 });

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<JsonException>();
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task 作業記録一覧APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します(HttpStatusCode statusCode)
    {
        handler.RespondWithJson<TimeRecordJson[]>([開始した記録], statusCode);

        var 操作 = () => tested.GetTimeRecordsAsync();

        (await 操作.Should().ThrowAsync<HttpRequestException>())
            .Which.StatusCode.Should().Be(statusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task 記録開始APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します(HttpStatusCode statusCode)
    {
        handler.RespondWithJson(開始した記録, statusCode);

        var 操作 = () => tested.StartTimeRecordAsync();

        (await 操作.Should().ThrowAsync<HttpRequestException>())
            .Which.StatusCode.Should().Be(statusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task 記録終了APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します(HttpStatusCode statusCode)
    {
        handler.RespondWithJson(終了した記録, statusCode);

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        (await 操作.Should().ThrowAsync<HttpRequestException>())
            .Which.StatusCode.Should().Be(statusCode);
    }

    [Fact]
    public async Task 作業記録一覧APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        handler.RespondWithJson(new[] { 開始した記録 }, HttpStatusCode.Unauthorized);

        var 操作 = () => tested.GetTimeRecordsAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    [Fact]
    public async Task 記録開始APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        handler.RespondWithJson(開始した記録, HttpStatusCode.Unauthorized);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    [Fact]
    public async Task 記録終了APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        handler.RespondWithJson(終了した記録, HttpStatusCode.Unauthorized);

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    public void Dispose() => client.Dispose();

    // APIのJSON契約を独立して定義するテスト用データです。
    sealed record TimeRecordJson(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("startedAt")] DateTimeOffset StartedAt,
        [property: JsonPropertyName("endedAt")] DateTimeOffset? EndedAt);
}
