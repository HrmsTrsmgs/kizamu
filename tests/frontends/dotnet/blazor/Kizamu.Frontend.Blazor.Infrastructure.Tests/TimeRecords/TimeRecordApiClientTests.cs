using System.Collections.Immutable;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation;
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
        var (nullの記録ID, 省略した記録ID) = Arrange所属と未指定を含む一覧応答("development", "research");

        var 記録 = await tested.GetTimeRecordsAsync();

        (記録.Single(it => it.Id == 記録ID).Project?.Id).Should().Be("development");
        (記録.Single(it => it.Id == 別の記録ID).Project?.Id).Should().Be("research");
        記録.Single(it => it.Id == nullの記録ID).Project.Should().BeNull();
        記録.Single(it => it.Id == 省略した記録ID).Project.Should().BeNull();
    }

    /// <summary>プロジェクト一覧と逆順の記録も所属を識別子で復元し、nullと省略は未指定として扱います。</summary>
    /// <returns>横断一覧の取得と各記録の所属の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-07 取得済みのプロジェクトと横断一覧の照合は未検証です。Blazorで所属の識別子と名前を復元するときに解除します。")]
    public async Task 一覧JSONのprojectIdで取得済みプロジェクトの識別子と名前を復元しnullと省略は未指定になります()
    {
        var (ログイン, セッション) =
            await Arrangeプロジェクト取得済みのセッションAsync(
                [new("開発", "development"), new("調査", "research")]);
        var (nullの記録ID, 省略した記録ID) = Arrange所属と未指定を含む一覧応答("research", "development");

        await ログイン.LoadRecordsAsync(セッション);

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer id-token", Times.Once());
        var 記録 = セッション.Recorder.Records;
        記録.Should().HaveCount(4);
        記録.Single(it => it.Id == 記録ID).Project.Should().BeEquivalentTo(new { Id = "research", Name = "調査" });
        記録.Single(it => it.Id == 別の記録ID).Project.Should().BeEquivalentTo(new { Id = "development", Name = "開発" });
        記録.Single(it => it.Id == nullの記録ID).Project.Should().BeNull();
        記録.Single(it => it.Id == 省略した記録ID).Project.Should().BeNull();
    }

    /// <summary>一部の所属が取得済みプロジェクトに見つからなければ、有効な記録も含めて一覧を確定しません。</summary>
    /// <returns>横断一覧の取得と失敗時の記録状態の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-08 未知の所属に対する処理は未検証です。Blazorで未知のprojectIdを含む一覧全体を取得失敗にするときに解除します。")]
    public async Task 一覧JSONに既知と未知のprojectIdが混在すると一覧全体の取得に失敗します()
    {
        var (ログイン, セッション) =
            await Arrangeプロジェクト取得済みのセッションAsync(
                [new("開発", "development"), new("調査", "research")]);
        Arrange所属と未指定を含む一覧応答("development", "unknown");

        await ログイン.LoadRecordsAsync(セッション);

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer id-token", Times.Once());
        セッション.Recorder.IsStateUnconfirmed.Should().BeTrue();
        セッション.Recorder.Records.Should().BeEmpty();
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

    /// <summary>プロジェクトを指定したときは、そのプロジェクトの記録一覧へ認証付きPOST要求だけを一度送ります。</summary>
    /// <returns>開始要求の送信と検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-10 Blazorは従来の開始URLとJSONを使用中です。指定時の送信先を切り替え、従来のJSON送信テストを置き換えるときに解除します。")]
    public async Task プロジェクトを指定するとそのプロジェクトの記録一覧へ認証付きPOST要求を一度送ります()
    {
        Arrangeプロジェクト指定の開始応答("development");

        await tested.StartTimeRecordAsync(new Project("開発", "development"));

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, "/api/projects/development/time-records", "Bearer id-token", Times.Once());
    }

    /// <summary>開始応答の所属が指定と一致すると、返る記録は指定したプロジェクトの識別子と名前を保持します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 開始応答のJSONのprojectIdが指定と一致すると記録は指定したプロジェクトの識別子と名前を保持します()
    {
        Arrangeプロジェクト指定の開始応答("development");

        TimeRecord 受信した記録 = await tested.StartTimeRecordAsync(new Project("開発", "development"));

        受信した記録.Project.Should().NotBeNull();
        受信した記録.Project.Id.Should().Be("development");
        受信した記録.Project.Name.Should().Be("開発");
    }

    /// <summary>プロジェクト指定の開始の成功応答で所属が指定と異なる場合は、不正な応答として扱います。</summary>
    /// <returns>開始要求と失敗の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-11 開始応答の所属の不一致は未検証です。Blazorで指定と異なるprojectIdを不正応答として扱うときに解除します。")]
    public async Task プロジェクトを指定した開始応答のJSONのprojectIdが指定と異なるとInvalidDataExceptionが発生します()
    {
        Arrangeプロジェクト指定の開始応答("research");

        var 操作 = () => tested.StartTimeRecordAsync(new Project("開発", "development"));

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    /// <summary>プロジェクト指定の開始の成功応答で所属が明示的なnullの場合は、不正な応答として扱います。</summary>
    /// <returns>開始要求と失敗の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-12 開始応答の所属のnullは未検証です。Blazorで指定時のnullのprojectIdを不正応答として扱うときに解除します。")]
    public async Task プロジェクトを指定した開始応答のJSONのprojectIdがnullだとInvalidDataExceptionが発生します()
    {
        Arrangeプロジェクト指定の開始応答(null);

        var 操作 = () => tested.StartTimeRecordAsync(new Project("開発", "development"));

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    /// <summary>プロジェクト指定の開始の成功応答で所属の項目がなくても、不正な応答として扱います。</summary>
    /// <returns>開始要求と失敗の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-13 開始応答の所属の省略は未検証です。Blazorで指定時のprojectIdの省略を不正応答として扱うときに解除します。")]
    public async Task プロジェクトを指定した開始応答のJSONにprojectIdがないとInvalidDataExceptionが発生します()
    {
        Arrange開始応答(HttpStatusCode.Created);

        var 操作 = () => tested.StartTimeRecordAsync(new Project("開発", "development"));

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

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

        await tested.EndTimeRecordAsync(終了対象の記録);

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, $"/api/time-records/{記録ID}/end", "Bearer id-token", Times.Once());
    }

    /// <summary>記録終了APIのJSON応答を作業記録へ変換します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIのJSON応答を作業記録へ変換します()
    {
        Arrange終了応答();

        TimeRecord 受信した記録 = await tested.EndTimeRecordAsync(終了対象の記録);

        受信した記録.Should().BeEquivalentTo(終了した記録);
    }

    /// <summary>終了応答に所属の項目がなくても、終了時刻を反映し、元のプロジェクトの識別子と名前を保持します。</summary>
    /// <returns>終了応答の受信と終了した記録の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-通信-03 終了時の所属の維持は未検証です。Blazorで所属を含まない終了応答の変換を確認するときに解除します。")]
    public async Task 終了応答のJSONにprojectIdがなくても終了時刻を反映し元のプロジェクトの識別子と名前を保持します()
    {
        Arrange終了応答();
        var 終了対象 = 終了対象の記録.AssignProject(new Project("開発", "development"));

        var 終了後の記録 = await tested.EndTimeRecordAsync(終了対象);

        終了後の記録.EndedAt.Should().Be(終了時刻);
        終了後の記録.Project.Should().NotBeNull();
        終了後の記録.Project.Id.Should().Be("development");
        終了後の記録.Project.Name.Should().Be("開発");
    }

    /// <summary>記録終了APIのJSON応答が指定と異なる記録IDを返すとInvalidDataExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIのJSON応答が指定と異なる記録IDを返すとInvalidDataExceptionが発生します()
    {
        handler.RespondWithJson(終了した記録 with { Id = 別の記録ID });

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    /// <summary>記録終了APIのJSON応答で終了時刻がnullだとInvalidDataExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIのJSON応答で終了時刻がnullだとInvalidDataExceptionが発生します()
    {
        handler.RespondWithJson(開始した記録);

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<InvalidDataException>();
    }

    /// <summary>記録終了APIのJSON応答に終了時刻がないとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録終了APIのJSON応答に終了時刻がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻 });

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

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

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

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

        var 操作 = () => tested.EndTimeRecordAsync(終了対象の記録);

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>このテストケースが所有するHTTPクライアントを解放します。</summary>
    public void Dispose() => client.Dispose();

    /// <summary>二つの所属と、所属のnullと省略をそれぞれ別の記録として返す一覧を用意します。</summary>
    /// <param name="firstProjectId">一件目の記録の所属先を示す識別子。</param>
    /// <param name="secondProjectId">二件目の記録の所属先を示す識別子。</param>
    /// <returns>所属の値がnullの記録と、所属の項目を省略した記録の識別子。</returns>
    (Guid NullProject, Guid OmittedProject) Arrange所属と未指定を含む一覧応答(
        string firstProjectId, string secondProjectId)
    {
        var nullの記録ID = Guid.NewGuid();
        var 省略した記録ID = Guid.NewGuid();
        handler.RespondWithJson<object[]>(
            [
                new { id = 記録ID, startedAt = 開始時刻, endedAt = 終了時刻, projectId = firstProjectId },
                new { id = 別の記録ID, startedAt = 開始時刻, endedAt = 終了時刻, projectId = secondProjectId },
                new { id = nullの記録ID, startedAt = 開始時刻, endedAt = 終了時刻, projectId = (string?)null },
                終了した記録 with { Id = 省略した記録ID },
            ]);
        return (nullの記録ID, 省略した記録ID);
    }

    /// <summary>記録の実通信クライアントと、指定したプロジェクト一覧を返すサービスでログインします。</summary>
    /// <param name="projects">横断一覧の所属と照合できるプロジェクト。</param>
    /// <returns>プロジェクト取得後の画面モデルと、記録取得の対象セッション。</returns>
    async Task<(RecordingSessionViewModel Login, RecordingViewSession Session)> Arrangeプロジェクト取得済みのセッションAsync(
        ImmutableArray<Project> projects)
    {
        var プロジェクト一覧 = ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(projects));
        var ログイン = new RecordingSessionViewModel(_ => tested, _ => プロジェクト一覧);
        await ログイン.SignInAsync("id-token");
        プロジェクト一覧.ShouldHaveReceivedListRequest(Times.Once());
        var セッション = ログイン.Session;
        セッション.Should().NotBeNull();
        セッション.ProjectTabs.IsListUnconfirmed.Should().BeFalse();
        return (ログイン, セッション);
    }

    /// <summary>通常の開始結果を含む応答に指定したHTTP状態を設定します。</summary>
    /// <param name="statusCode">通常の開始結果と組み合わせる HTTP ステータス。省略時は正常な応答。</param>
    void Arrange開始応答(HttpStatusCode statusCode = HttpStatusCode.OK) =>
        handler.RespondWithJson(開始した記録, statusCode);

    /// <summary>通常の開始結果に、指定した所属先の識別子を加えた応答を返します。</summary>
    /// <param name="projectId">開始応答に含める所属先の識別子。nullの場合も項目を含めます。</param>
    void Arrangeプロジェクト指定の開始応答(string? projectId) =>
        handler.RespondWithJson(new { id = 記録ID, startedAt = 開始時刻, endedAt = (DateTimeOffset?)null, projectId }, HttpStatusCode.Created);

    /// <summary>通常の終了結果を含む応答に指定したHTTP状態を設定します。</summary>
    /// <param name="statusCode">通常の終了結果と組み合わせる HTTP ステータス。省略時は正常な応答。</param>
    void Arrange終了応答(HttpStatusCode statusCode = HttpStatusCode.OK) =>
        handler.RespondWithJson(終了した記録, statusCode);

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
