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

/// <summary>一覧・開始・終了・削除・復元APIの要求、JSON応答の復元と、失敗を呼び出し側へ伝える契約を検証します。</summary>
public sealed class TimeRecordApiClientTests : IDisposable
{
    /// <summary>要求の対象と応答で同じ作業を指すための固定識別子です。</summary>
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    /// <summary>指定と異なる作業の終了応答を検出するために使用する識別子です。</summary>
    static readonly Guid 別の記録ID = Guid.Parse("019cdeac-b600-7000-8000-000000000002");
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>記録の終了結果や経過時間の期待値に使う固定の時刻です。</summary>
    static readonly DateTimeOffset 終了時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
    /// <summary>終了・削除・復元の要求対象に渡す進行中の作業記録です。</summary>
    readonly TimeRecord 記録中の記録 = new(記録ID, 開始時刻, null);
    /// <summary>終了時刻が未設定の、開始済みの作業を表す応答データです。</summary>
    readonly TimeRecordJson 開始した記録 = new(記録ID, 開始時刻, null);
    /// <summary>同じ記録が終了した状態を、固定の終了時刻で表す応答データです。</summary>
    readonly TimeRecordJson 終了した記録 = new(記録ID, 開始時刻, 終了時刻);
    /// <summary>指定したAPI応答を返し、実際に送られたHTTP要求を検証するためのハンドラーです。</summary>
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client;
    /// <summary>記録の一覧・開始・終了・削除・復元のHTTP契約を検査するクライアントです。</summary>
    readonly TimeRecordApiClient tested;

    /// <summary>既定の認証情報付き要求を観測でき、通常は空の一覧を受信する作業記録APIクライアントを用意します。</summary>
    public TimeRecordApiClientTests()
    {
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        tested = new(client, "id-token");
        handler.RespondWithJson<TimeRecordJson[]>([]);
    }

    /// <summary>作業記録一覧の取得では一覧APIへの認証付きGET要求だけを一度送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 作業記録一覧の取得には一覧APIへGET要求を送ります()
    {
        await tested.GetTimeRecordsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer id-token", Times.Once());
    }

    /// <summary>記録一覧APIのJSONに並んだ順に作業記録が返ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録一覧APIのJSONに並んだ順に作業記録が返ります()
    {
        TimeRecordJson[] 記録 = [開始した記録, new(別の記録ID, 開始時刻, 終了時刻)];
        handler.RespondWithJson(記録);

        ImmutableArray<TimeRecord> 受信した記録 = await tested.GetTimeRecordsAsync();

        受信した記録.Should().BeEquivalentTo(記録, it => it.WithStrictOrdering());
    }

    /// <summary>一覧JSONで指定された所属を記録ごとに復元し、nullと省略は未指定として扱います。</summary>
    /// <returns>記録一覧の受信と所属の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-01 一覧での所属の復元は未検証です。Blazorの通信クライアントで記録ごとの所属を確認するときに解除します。")]
    public async Task 一覧JSONでは記録ごとにprojectIdで所属を区別しnullと省略は未指定になります()
    {
        var (nullの記録ID, 省略した記録ID) =
            ArrangeFor一覧JSONでは記録ごとにprojectIdで所属を区別しnullと省略は未指定になります("development", "research");

        var 記録 = await tested.GetTimeRecordsAsync();

        (記録.Single(it => it.Id == 記録ID).Project?.Id).Should().Be("development");
        (記録.Single(it => it.Id == 別の記録ID).Project?.Id).Should().Be("research");
        記録.Single(it => it.Id == nullの記録ID).Project.Should().BeNull();
        記録.Single(it => it.Id == 省略した記録ID).Project.Should().BeNull();
    }

    /// <summary>二つの所属と、所属のnullと省略をそれぞれ別の記録として返す一覧を用意します。</summary>
    /// <param name="developmentId">通常の記録IDに対応する開発プロジェクトの識別子。</param>
    /// <param name="researchId">別の記録IDに対応する調査プロジェクトの識別子。</param>
    /// <returns>所属の値がnullの記録と、所属の項目を省略した記録の識別子。</returns>
    (Guid NullProject, Guid OmittedProject) ArrangeFor一覧JSONでは記録ごとにprojectIdで所属を区別しnullと省略は未指定になります(
        string developmentId, string researchId)
    {
        var nullの記録ID = Guid.NewGuid();
        var 省略した記録ID = Guid.NewGuid();
        handler.RespondWithJson<object[]>(
            [
                new { id = 記録ID, startedAt = 開始時刻, endedAt = 終了時刻, projectId = developmentId },
                new { id = 別の記録ID, startedAt = 開始時刻, endedAt = 終了時刻, projectId = researchId },
                new { id = nullの記録ID, startedAt = 開始時刻, endedAt = 終了時刻, projectId = (string?)null },
                終了した記録 with { Id = 省略した記録ID },
            ]);
        return (nullの記録ID, 省略した記録ID);
    }

    /// <summary>記録一覧APIの成功応答JSONにnullの要素があるとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録一覧APIの成功応答JSONにnullの要素があるとJsonExceptionが発生します()
    {
        handler.RespondWithJson<object?[]>([null]);

        var 操作 = () => tested.GetTimeRecordsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>記録一覧APIの成功応答JSONに終了時刻がない記録があるとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録一覧APIの成功応答JSONに終了時刻がない記録があるとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new[] { new { id = 記録ID, startedAt = 開始時刻 } });

        var 操作 = () => tested.GetTimeRecordsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>作業記録の開始では記録開始APIへの認証付きPOST要求だけを一度送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 作業記録の開始には記録開始APIへPOST要求を送ります()
    {
        Arrange開始応答();

        await tested.StartTimeRecordAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, "/api/time-records/start", "Bearer id-token", Times.Once());
    }

    /// <summary>プロジェクトを指定した開始要求にその識別子をJSONで送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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
    /// <returns>開始要求の本文が到着した時点で、そのメディアタイプと内容を返すタスク。</returns>
    Task<(string? MediaType, string Body)> ArrangeForプロジェクトを指定して記録を開始すると識別子をJSONのprojectIdで送ります() =>
        handler.RespondWithJsonCapturingContent(開始した記録, HttpStatusCode.Created);

    /// <summary>開始応答の識別子が指定と一致すると、返る記録は指定と同じ識別子のプロジェクトの所属を持ちます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 指定と一致するprojectIdを持つJSON応答で開始した記録は指定と同じ識別子のプロジェクトに所属します()
    {
        ArrangeFor指定と一致するprojectIdを持つJSON応答で開始した記録は指定と同じ識別子のプロジェクトに所属します("development");

        TimeRecord 受信した記録 = await tested.StartTimeRecordAsync(new Project("開発", "development"));

        受信した記録.Project.Should().NotBeNull();
        受信した記録.Project.Id.Should().Be("development");
    }

    /// <summary>通常の開始結果に、指定した所属先の識別子を加えた応答を返します。</summary>
    /// <param name="projectId">開始応答に含める所属先の識別子。</param>
    void ArrangeFor指定と一致するprojectIdを持つJSON応答で開始した記録は指定と同じ識別子のプロジェクトに所属します(string projectId) =>
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻, endedAt = (DateTimeOffset?)null, projectId }, HttpStatusCode.Created);

    /// <summary>記録開始APIのJSON応答を作業記録へ変換します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始APIのJSON応答を作業記録へ変換します()
    {
        Arrange開始応答();

        TimeRecord 受信した記録 = await tested.StartTimeRecordAsync();

        受信した記録.Should().BeEquivalentTo(開始した記録);
    }

    /// <summary>記録開始APIの成功応答JSONがnullだとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始APIの成功応答JSONがnullだとJsonExceptionが発生します()
    {
        handler.RespondWithJson<object?>(null, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>記録開始APIの成功応答JSONに開始時刻がないとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始APIの成功応答JSONに開始時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, endedAt = (DateTimeOffset?)null }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>記録開始APIの成功応答JSONに記録IDがないとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始APIの成功応答JSONに記録IDがないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { startedAt = 開始時刻, endedAt = (DateTimeOffset?)null }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>記録開始APIの成功応答JSONに終了時刻がないとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始APIの成功応答JSONに終了時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻 }, HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>作業記録の終了では指定した記録IDの終了APIへの認証付きPOST要求だけを一度送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 作業記録の終了には指定した記録IDの終了APIへPOST要求を送ります()
    {
        Arrange終了応答();

        await tested.EndTimeRecordAsync(記録中の記録);

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, $"/api/time-records/{記録ID}/end", "Bearer id-token", Times.Once());
    }

    /// <summary>記録終了APIのJSON応答を作業記録へ変換します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIのJSON応答を作業記録へ変換します()
    {
        Arrange終了応答();

        TimeRecord 受信した記録 = await tested.EndTimeRecordAsync(記録中の記録);

        受信した記録.Should().BeEquivalentTo(終了した記録);
    }

    /// <summary>終了応答に所属の項目がなくても、終了した記録は要求時のプロジェクトに所属します。</summary>
    /// <returns>終了応答の受信と終了した記録の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-03 終了時の所属の維持は未検証です。Blazorで所属を含まない終了応答の変換を確認するときに解除します。")]
    public async Task 終了応答のJSONにprojectIdがなくても終了した記録は元のプロジェクトに所属します()
    {
        Arrange終了応答();
        var 終了対象 = 記録中の記録.AssignProject(new Project("開発", "development"));

        var 終了後の記録 = await tested.EndTimeRecordAsync(終了対象);

        終了後の記録.EndedAt.Should().Be(終了時刻);
        (終了後の記録.Project?.Id).Should().Be("development");
    }

    /// <summary>記録終了APIのJSON応答が指定と異なる記録IDを返すとInvalidDataExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIのJSON応答が指定と異なる記録IDを返すとInvalidDataExceptionが発生します()
    {
        handler.RespondWithJson(終了した記録 with { Id = 別の記録ID });

        var 操作 = () => tested.EndTimeRecordAsync(記録中の記録);

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    /// <summary>記録終了APIのJSON応答で終了時刻がnullだとInvalidDataExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIのJSON応答で終了時刻がnullだとInvalidDataExceptionが発生します()
    {
        handler.RespondWithJson(開始した記録);

        var 操作 = () => tested.EndTimeRecordAsync(記録中の記録);

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    /// <summary>記録終了APIのJSON応答に終了時刻がないとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIのJSON応答に終了時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻 });

        var 操作 = () => tested.EndTimeRecordAsync(記録中の記録);

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>作業記録一覧APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します。</summary>
    /// <param name="statusCode">正常な記録一覧の本文と組み合わせるエラーステータス。例外に保持されることを確かめます。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します()
    {
        Arrange開始応答(HttpStatusCode.Forbidden);

        var 操作 = () => tested.StartTimeRecordAsync();

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>プロジェクトを指定した開始でも、HTTPエラーはステータスコード付きの例外として呼び出し元へ伝わります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクトを指定した記録開始APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します()
    {
        Arrange開始応答(HttpStatusCode.Forbidden);

        var 操作 = () => tested.StartTimeRecordAsync(new Project("開発", "development"));

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>記録終了APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIの応答がHTTPエラーなら本文が正常でもステータスコード付きの例外が発生します()
    {
        Arrange終了応答(HttpStatusCode.Forbidden);

        var 操作 = () => tested.EndTimeRecordAsync(記録中の記録);

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>作業記録一覧APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 作業記録一覧APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange記録が一件の一覧応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.GetTimeRecordsAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>記録開始APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange開始応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.StartTimeRecordAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>プロジェクトを指定した開始でも、認証の拒否は再ログインが必要なこととして呼び出し元へ伝わります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクトを指定した記録開始APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange開始応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.StartTimeRecordAsync(new Project("開発", "development"));

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>記録終了APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange終了応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.EndTimeRecordAsync(記録中の記録);

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>記録の削除では指定した記録IDの記録APIへの認証付きDELETE要求だけを一度送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 作業記録の削除には指定した記録IDの記録APIへDELETE要求を送ります()
    {
        Arrange本文のない応答(HttpStatusCode.NoContent);

        await tested.DeleteTimeRecordAsync(記録中の記録);

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Delete, $"/api/time-records/{記録ID}", "Bearer id-token", Times.Once());
    }

    /// <summary>削除した記録の復元では指定した記録IDの復元APIへの認証付きPOST要求だけを一度送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 削除した作業記録の復元には指定した記録IDの復元APIへPOST要求を送ります()
    {
        Arrange本文のない応答(HttpStatusCode.NoContent);

        await tested.RestoreTimeRecordAsync(記録中の記録);

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, $"/api/time-records/{記録ID}/restore", "Bearer id-token", Times.Once());
    }

    /// <summary>削除する記録がサーバーにないと、ステータスコード付きの例外が発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録の削除APIの応答がHTTPNotFoundならステータスコード付きの例外が発生します()
    {
        Arrange本文のない応答(HttpStatusCode.NotFound);

        var 操作 = () => tested.DeleteTimeRecordAsync(記録中の記録);

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>記録の削除APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録の削除APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange本文のない応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.DeleteTimeRecordAsync(記録中の記録);

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>復元する記録が別の記録と重なると、ステータスコード付きの例外が発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録の復元APIの応答がHTTPConflictならステータスコード付きの例外が発生します()
    {
        Arrange本文のない応答(HttpStatusCode.Conflict);

        var 操作 = () => tested.RestoreTimeRecordAsync(記録中の記録);

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    /// <summary>記録の復元APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録の復元APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します()
    {
        Arrange本文のない応答(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.RestoreTimeRecordAsync(記録中の記録);

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>このテストケースが所有するHTTPクライアントを解放します。</summary>
    public void Dispose() => client.Dispose();

    /// <summary>通常の開始結果を含む応答に指定したHTTP状態を設定します。</summary>
    /// <param name="statusCode">通常の開始結果と組み合わせる HTTP ステータス。省略時は正常な応答。</param>
    void Arrange開始応答(HttpStatusCode statusCode = HttpStatusCode.OK) =>
        handler.RespondWithJson(開始した記録, statusCode);

    /// <summary>通常の終了結果を含む応答に指定したHTTP状態を設定します。</summary>
    /// <param name="statusCode">通常の終了結果と組み合わせる HTTP ステータス。省略時は正常な応答。</param>
    void Arrange終了応答(HttpStatusCode statusCode = HttpStatusCode.OK) =>
        handler.RespondWithJson(終了した記録, statusCode);

    /// <summary>本文のない応答に指定したHTTP状態を設定します。</summary>
    /// <param name="statusCode">応答の HTTP ステータス。</param>
    void Arrange本文のない応答(HttpStatusCode statusCode) => handler.RespondWith(() => new(statusCode));

    /// <summary>通常の記録一件を含む一覧応答に指定したHTTP状態を設定します。</summary>
    /// <param name="statusCode">記録一件を含む一覧応答の HTTP ステータス。</param>
    void Arrange記録が一件の一覧応答(HttpStatusCode statusCode) =>
        handler.RespondWithJson<TimeRecordJson[]>([開始した記録], statusCode);

    /// <summary>実際の応答型から独立して、模擬サーバーが返す記録JSONの項目を定義します。</summary>
    /// <param name="Id">模擬応答で返す作業記録の識別子。</param>
    /// <param name="StartedAt">模擬応答に含める記録の開始時刻。</param>
    /// <param name="EndedAt">模擬応答に含める終了時刻。null で記録中を表します。</param>
    sealed record TimeRecordJson(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("startedAt")] DateTimeOffset StartedAt,
        [property: JsonPropertyName("endedAt")] DateTimeOffset? EndedAt);
}
