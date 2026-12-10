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

/// <summary>一覧・開始・終了APIの要求、JSON応答の復元と、失敗を呼び出し側へ伝える契約を検証します。</summary>
public sealed class TimeRecordApiClientTests : IDisposable
{
    /// <summary>開始時と終了時の応答が同じ作業を指すか比較するための固定識別子です。</summary>
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    /// <summary>指定と異なる作業の終了応答を検出するために使用する識別子です。</summary>
    static readonly Guid 別の記録ID = Guid.Parse("019cdeac-b600-7000-8000-000000000002");
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>記録の終了結果や経過時間の期待値に使う固定の時刻です。</summary>
    static readonly DateTimeOffset 終了時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
    /// <summary>サーバーへ終了要求を送る対象となる進行中の作業記録です。</summary>
    readonly TimeRecord 終了対象の記録 = new(記録ID, 開始時刻, null);
    /// <summary>終了時刻が未設定の、開始済みの作業を表す応答データです。</summary>
    readonly TimeRecordJson 開始した記録 = new(記録ID, 開始時刻, null);
    /// <summary>同じ記録が終了した状態を、固定の終了時刻で表す応答データです。</summary>
    readonly TimeRecordJson 終了した記録 = new(記録ID, 開始時刻, 終了時刻);
    /// <summary>指定したAPI応答を返し、実際に送られたHTTP要求を検証するためのハンドラーです。</summary>
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client;
    /// <summary>記録の一覧・開始・終了のHTTP契約を検査するクライアントです。</summary>
    readonly TimeRecordApiClient tested;

    /// <summary>固定のトークンとテスト用のHTTPハンドラーで作業記録APIクライアントを作り、空の一覧応答を用意します。</summary>
    public TimeRecordApiClientTests()
    {
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        tested = new(client, "id-token");
        handler.RespondWithJson<TimeRecordJson[]>([]);
    }

    /// <summary>作業記録一覧の取得には一覧APIへGET要求を送ります。</summary>
    [Fact]
    public async Task 作業記録一覧の取得には一覧APIへGET要求を送ります()
    {
        await tested.GetTimeRecordsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer id-token", Times.Once());
    }

    /// <summary>記録一覧APIのJSONに並んだ順に作業記録が返ります。</summary>
    [Fact]
    public async Task 記録一覧APIのJSONに並んだ順に作業記録が返ります()
    {
        TimeRecordJson[] 記録 = [開始した記録, new(別の記録ID, 開始時刻, 終了時刻)];
        handler.RespondWithJson(記録);

        ImmutableArray<TimeRecord> 受信した記録 = await tested.GetTimeRecordsAsync();

        受信した記録.Should().BeEquivalentTo(記録, it => it.WithStrictOrdering());
    }

    /// <summary>記録一覧APIの成功応答JSONにnullの要素があるとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task 記録一覧APIの成功応答JSONにnullの要素があるとJsonExceptionが発生します()
    {
        handler.RespondWithJson<object?[]>([null]);

        var 操作 = () => tested.GetTimeRecordsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>記録一覧APIの成功応答JSONに終了時刻がない記録があるとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task 記録一覧APIの成功応答JSONに終了時刻がない記録があるとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new[] { new { id = 記録ID, startedAt = 開始時刻 } });

        var 操作 = () => tested.GetTimeRecordsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>作業記録の開始には記録開始APIへPOST要求を送ります。</summary>
    [Fact]
    public async Task 作業記録の開始には記録開始APIへPOST要求を送ります()
    {
        Arrange開始応答();

        await tested.StartTimeRecordAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, "/api/time-records/start", "Bearer id-token", Times.Once());
    }

    /// <summary>プロジェクトを指定した開始要求にその識別子をJSONで送ります。</summary>
    [Fact]
    public async Task プロジェクトを指定して記録を開始すると識別子をJSONのprojectIdで送ります()
    {
        var request = ArrangeForプロジェクトを指定して記録を開始すると識別子をJSONのprojectIdで送ります();

        await tested.StartTimeRecordAsync(new Project("開発", "development"));

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, "/api/time-records/start", "Bearer id-token", Times.Once());
        var (mediaType, body) = await request;
        mediaType.Should().Be("application/json");
        JsonSerializer.Deserialize<Dictionary<string, string>>(body).Should().Contain("projectId", "development");
    }

    /// <summary>開始要求のメディアタイプと本文を捕捉し、通常の開始結果を返します。</summary>
    Task<(string? MediaType, string Body)> ArrangeForプロジェクトを指定して記録を開始すると識別子をJSONのprojectIdで送ります() =>
        handler.RespondWithJsonCapturingContent(開始した記録, HttpStatusCode.Created);

    /// <summary>開始応答の識別子が指定と一致すると、返る記録は指定と同じ識別子のプロジェクトの所属を持ちます。</summary>
    [Fact]
    public async Task 指定と一致するprojectIdを持つJSON応答で開始した記録は指定と同じ識別子のプロジェクトに所属します()
    {
        ArrangeFor指定と一致するprojectIdを持つJSON応答で開始した記録は指定と同じ識別子のプロジェクトに所属します("development");

        TimeRecord 受信した記録 = await tested.StartTimeRecordAsync(new Project("開発", "development"));

        受信した記録.Project.Should().NotBeNull();
        受信した記録.Project.Id.Should().Be("development");
    }

    /// <summary>通常の開始結果に、指定した所属先の識別子を加えた応答を返します。</summary>
    void ArrangeFor指定と一致するprojectIdを持つJSON応答で開始した記録は指定と同じ識別子のプロジェクトに所属します(string projectId) =>
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻, endedAt = (DateTimeOffset?)null, projectId }, HttpStatusCode.Created);

    /// <summary>記録開始APIのJSON応答を作業記録へ変換します。</summary>
    [Fact]
    public async Task 記録開始APIのJSON応答を作業記録へ変換します()
    {
        Arrange開始応答();

        TimeRecord 受信した記録 = await tested.StartTimeRecordAsync();

        受信した記録.Should().BeEquivalentTo(開始した記録);
    }

    /// <summary>記録開始APIの成功応答JSONがnullだとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task 記録開始APIの成功応答JSONがnullだとJsonExceptionが発生します()
    {
        handler.RespondWithJson<object?>(null, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>記録開始APIの成功応答JSONに開始時刻がないとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task 記録開始APIの成功応答JSONに開始時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, endedAt = (DateTimeOffset?)null }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>記録開始APIの成功応答JSONに記録IDがないとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task 記録開始APIの成功応答JSONに記録IDがないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { startedAt = 開始時刻, endedAt = (DateTimeOffset?)null }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>記録開始APIの成功応答JSONに終了時刻がないとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task 記録開始APIの成功応答JSONに終了時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻 }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>作業記録の終了には指定した記録IDの終了APIへPOST要求を送ります。</summary>
    [Fact]
    public async Task 作業記録の終了には指定した記録IDの終了APIへPOST要求を送ります()
    {
        Arrange終了応答();

        await tested.EndTimeRecordAsync(終了対象の記録);

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, $"/api/time-records/{記録ID}/end", "Bearer id-token", Times.Once());
    }

    /// <summary>記録終了APIのJSON応答を作業記録へ変換します。</summary>
    [Fact]
    public async Task 記録終了APIのJSON応答を作業記録へ変換します()
    {
        Arrange終了応答();

        TimeRecord 受信した記録 = await tested.EndTimeRecordAsync(終了対象の記録);

        受信した記録.Should().BeEquivalentTo(終了した記録);
    }

    /// <summary>記録終了APIのJSON応答が指定と異なる記録IDを返すとInvalidDataExceptionが発生します。</summary>
    [Fact]
    public async Task 記録終了APIのJSON応答が指定と異なる記録IDを返すとInvalidDataExceptionが発生します()
    {
        handler.RespondWithJson(終了した記録 with { Id = 別の記録ID });

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    /// <summary>記録終了APIのJSON応答で終了時刻がnullだとInvalidDataExceptionが発生します。</summary>
    [Fact]
    public async Task 記録終了APIのJSON応答で終了時刻がnullだとInvalidDataExceptionが発生します()
    {
        handler.RespondWithJson(開始した記録);

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    /// <summary>記録終了APIのJSON応答に終了時刻がないとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task 記録終了APIのJSON応答に終了時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻 });

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>作業記録一覧APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します。</summary>
    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task 作業記録一覧APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します(HttpStatusCode statusCode)
    {
        Arrange記録が一件の一覧応答(statusCode);

        var 操作 = () => tested.GetTimeRecordsAsync();

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(statusCode);
    }

    /// <summary>記録開始APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します。</summary>
    [Fact]
    public async Task 記録開始APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します()
    {
        Arrange開始応答(HttpStatusCode.Forbidden);

        var 操作 = () => tested.StartTimeRecordAsync();

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>プロジェクトを指定した開始でも、HTTPエラーはステータスコード付きの例外として呼び出し元へ伝わります。</summary>
    [Fact(Skip = "Blazorプロジェクト指定開始の失敗通知 1: 指定した開始のHTTPエラーの伝わり方を直接検証する工程に着手するときに解除する")]
    public async Task プロジェクトを指定した記録開始APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します()
    {
        Arrange開始応答(HttpStatusCode.Forbidden);

        var 操作 = () => tested.StartTimeRecordAsync(new Project("開発", "development"));

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>記録終了APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します。</summary>
    [Fact]
    public async Task 記録終了APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します()
    {
        Arrange終了応答(HttpStatusCode.Forbidden);

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>作業記録一覧APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します。</summary>
    [Fact]
    public async Task 作業記録一覧APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange記録が一件の一覧応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.GetTimeRecordsAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>記録開始APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します。</summary>
    [Fact]
    public async Task 記録開始APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange開始応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>プロジェクトを指定した開始でも、認証の拒否は再ログインが必要なこととして呼び出し元へ伝わります。</summary>
    [Fact(Skip = "Blazorプロジェクト指定開始の失敗通知 2: 指定した開始の認証拒否の伝わり方を直接検証する工程に着手するときに解除する")]
    public async Task プロジェクトを指定した記録開始APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange開始応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.StartTimeRecordAsync(new Project("開発", "development"));

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>記録終了APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します。</summary>
    [Fact]
    public async Task 記録終了APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange終了応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>このテストケースが所有するHTTPクライアントを解放します。</summary>
    public void Dispose() => client.Dispose();

    /// <summary>通常の開始結果を含む応答に指定したHTTP状態を設定します。</summary>
    void Arrange開始応答(HttpStatusCode statusCode = HttpStatusCode.OK) =>
        handler.RespondWithJson(開始した記録, statusCode);

    /// <summary>通常の終了結果を含む応答に指定したHTTP状態を設定します。</summary>
    void Arrange終了応答(HttpStatusCode statusCode = HttpStatusCode.OK) =>
        handler.RespondWithJson(終了した記録, statusCode);

    /// <summary>通常の記録一件を含む一覧応答に指定したHTTP状態を設定します。</summary>
    void Arrange記録が一件の一覧応答(HttpStatusCode statusCode) =>
        handler.RespondWithJson<TimeRecordJson[]>([開始した記録], statusCode);

    /// <summary>実際の応答型から独立して、模擬サーバーが返す記録JSONの項目を定義します。</summary>
    sealed record TimeRecordJson(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("startedAt")] DateTimeOffset StartedAt,
        [property: JsonPropertyName("endedAt")] DateTimeOffset? EndedAt);
}
