using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Clockify;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Clockify;

using static Kizamu.TestSupport.TestCancellation;

public sealed class ClockifyApiClientTests : IDisposable
{
    const string WorkspaceId = "test-workspace";
    const string ProjectId = "test-project";
    const string ApiKey = "synthetic-clockify-api-key";

    static readonly (DateTimeOffset StartedAt, DateTimeOffset EndedAt) Interval =
        (new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero), new(2026, 8, 1, 9, 30, 0, TimeSpan.Zero));

    readonly ClockifyRequestRecorder handler = new();
    readonly HttpClient httpClient;
    readonly ClockifyApiClient tested;

    public ClockifyApiClientTests()
    {
        httpClient = new(handler) { BaseAddress = new("https://clockify.example/") };
        tested = new(httpClient, ApiKey);
    }

    [Fact(Skip = "Clockify 1。登録処理が未実装のため、作成応答のIDを返す動作のRedに着手するときに解除する")]
    public async Task 終了済みの区間をClockifyに登録すると作成応答のJSONのIDが返ります()
    {
        const string 作成された記録ID = "created-entry-id";
        handler.RespondWith(() => CreatedTimeEntryResponse(作成された記録ID));

        (await tested.CreateTimeEntryAsync(WorkspaceId, Interval, ProjectId, CancellationToken))
            .Should().Be(作成された記録ID);
    }

    [Fact(Skip = "Clockify 2。要求の送信先が未実装のため、指定ワークスペースへのPOSTのRedに着手するときに解除する")]
    public async Task 終了済みの区間は指定したClockifyワークスペースの作成APIへPOSTします()
    {
        await tested.CreateTimeEntryAsync("target-workspace", Interval, ProjectId, CancellationToken);

        handler.Method.Should().Be(HttpMethod.Post);
        handler.Path.Should().Be("/api/v1/workspaces/target-workspace/time-entries");
    }

    [Fact(Skip = "Clockify 3。認証ヘッダーが未実装のため、APIキーの送信のRedに着手するときに解除する")]
    public async Task Clockifyへの登録要求のXApiKeyヘッダーには渡されたAPIキーが入ります()
    {
        await tested.CreateTimeEntryAsync(WorkspaceId, Interval, ProjectId, CancellationToken);

        handler.ApiKeys.Should().Equal(ApiKey);
    }

    [Fact(Skip = "Clockify 4。区間のJSON変換が未実装のため、開始時刻と終了時刻のUTC変換のRedに着手するときに解除する")]
    public async Task UTC以外で指定した区間の開始時刻と終了時刻をUTCの日時としてJSONで送ります()
    {
        var 開始時刻 = new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.FromHours(9));
        var 終了時刻 = 開始時刻.AddMinutes(30);

        await tested.CreateTimeEntryAsync(WorkspaceId, (開始時刻, 終了時刻), ProjectId, CancellationToken);

        handler.MediaType.Should().Be("application/json");
        using var json = handler.ReadRequestJson();
        AssertUtcTimestamp(json.RootElement, "start", new(2026, 8, 1, 0, 0, 0, TimeSpan.Zero));
        AssertUtcTimestamp(json.RootElement, "end", new(2026, 8, 1, 0, 30, 0, TimeSpan.Zero));
    }

    [Fact(Skip = "Clockify 5。プロジェクトIDのJSON変換が未実装のため、指定プロジェクトへの登録のRedに着手するときに解除する")]
    public async Task 指定したClockifyプロジェクトのIDを登録要求のJSONのprojectIdに入れます()
    {
        await tested.CreateTimeEntryAsync(WorkspaceId, Interval, "target-project", CancellationToken);

        using var json = handler.ReadRequestJson();
        json.RootElement.GetProperty("projectId").GetString().Should().Be("target-project");
    }

    [Theory]
    [InlineData(
        HttpStatusCode.Unauthorized,
        Skip = "Clockify 6。失敗応答の処理が未実装のため、401を伝える動作のRedに着手するときに解除する")]
    [InlineData(
        HttpStatusCode.Forbidden,
        Skip = "Clockify 7。失敗応答の処理が未実装のため、403を伝える動作のRedに着手するときに解除する")]
    [InlineData(
        HttpStatusCode.TooManyRequests,
        Skip = "Clockify 8。失敗応答の処理が未実装のため、429を伝える動作のRedに着手するときに解除する")]
    [InlineData(
        HttpStatusCode.InternalServerError,
        Skip = "Clockify 9。失敗応答の処理が未実装のため、500を伝える動作のRedに着手するときに解除する")]
    public async Task ClockifyがHTTPエラーを返すとそのステータスを持つ通信例外になります(HttpStatusCode statusCode)
    {
        handler.RespondWith(() => new(statusCode));

        var 登録する = () => tested.CreateTimeEntryAsync(WorkspaceId, Interval, ProjectId, CancellationToken);

        var 失敗 = await 登録する.Should().ThrowAsync<HttpRequestException>();
        失敗.Which.StatusCode.Should().Be(statusCode);
    }

    [Theory]
    [InlineData(
        "{",
        Skip = "Clockify 10。応答JSONの検証が未実装のため、不正なJSONを受け取る例のRedに着手するときに解除する")]
    [InlineData(
        "{}",
        Skip = "Clockify 11。応答JSONの検証が未実装のため、IDが欠けている例のRedに着手するときに解除する")]
    public async Task 作成応答のJSONが不正かIDが欠けているとJSON例外になります(string responseJson)
    {
        handler.RespondWith(
            () => new(HttpStatusCode.Created)
            {
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
            });

        var 登録する = () => tested.CreateTimeEntryAsync(WorkspaceId, Interval, ProjectId, CancellationToken);

        await 登録する.Should().ThrowAsync<JsonException>();
    }

    [Fact(Skip = "Clockify 12。登録処理が未実装のため、タイムアウトを伝える動作のRedに着手するときに解除する")]
    public async Task Clockifyへの登録がタイムアウトすると原因がタイムアウトだと分かります()
    {
        handler.RespondWith(() => throw new TaskCanceledException("Simulated HTTP timeout.", new TimeoutException()));

        var 登録する = () => tested.CreateTimeEntryAsync(WorkspaceId, Interval, ProjectId, CancellationToken);

        var 失敗 = await 登録する.Should().ThrowAsync<OperationCanceledException>();
        失敗.Which.InnerException.Should().BeOfType<TimeoutException>();
    }

    [Fact(Skip = "Clockify 13。登録処理が未実装のため、応答途中の通信切断を伝える動作のRedに着手するときに解除する")]
    public async Task Clockifyの応答が途中で切れると応答が途切れたことを示す通信例外になります()
    {
        handler.RespondWith(() => throw new HttpRequestException(HttpRequestError.ResponseEnded));

        var 登録する = () => tested.CreateTimeEntryAsync(WorkspaceId, Interval, ProjectId, CancellationToken);

        var 失敗 = await 登録する.Should().ThrowAsync<HttpRequestException>();
        失敗.Which.HttpRequestError.Should().Be(HttpRequestError.ResponseEnded);
    }

    public void Dispose() => httpClient.Dispose();

    static void AssertUtcTimestamp(JsonElement json, string fieldName, DateTimeOffset expected)
    {
        var timestamp = json.GetProperty(fieldName);
        timestamp.GetString().Should().MatchRegex(@"(?:Z|+00:00)z");
        timestamp.GetDateTimeOffset().Should().Be(expected);
    }

    static HttpResponseMessage CreatedTimeEntryResponse(string entryId) =>
        new(HttpStatusCode.Created)
        {
            Content = JsonContent.Create(new { id = entryId })
        };

    sealed class ClockifyRequestRecorder : HttpMessageHandler
    {
        Func<HttpResponseMessage> createResponse = () => CreatedTimeEntryResponse("default-created-entry");
        string body = "";

        public HttpMethod? Method { get; private set; }
        public string? Path { get; private set; }
        public string[] ApiKeys { get; private set; } = [];
        public string? MediaType { get; private set; }

        public void RespondWith(Func<HttpResponseMessage> response) => createResponse = response;

        public JsonDocument ReadRequestJson() => JsonDocument.Parse(body);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            Path = request.RequestUri?.AbsolutePath;
            ApiKeys = request.Headers.TryGetValues("X-Api-Key", out var values) ? [.. values] : [];
            MediaType = request.Content?.Headers.ContentType?.MediaType;
            body = request.Content is { } content ? await content.ReadAsStringAsync(cancellationToken) : "";

            return createResponse();
        }
    }
}
