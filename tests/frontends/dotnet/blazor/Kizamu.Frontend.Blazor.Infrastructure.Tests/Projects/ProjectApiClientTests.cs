using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.Projects;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.Projects;

/// <summary>登録・一覧APIへの認証付き要求、応答のプロジェクトへの復元、認証切れや不正な応答の扱いを検証します。</summary>
public sealed class ProjectApiClientTests : IDisposable
{
    /// <summary>指定したAPI応答を返し、実際に送られたHTTP要求を検証するためのハンドラーです。</summary>
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client;
    /// <summary>プロジェクトのHTTP要求と、応答からの復元を確認するクライアントです。</summary>
    readonly ProjectApiClient tested;
    /// <summary>画面が利用する一覧取得境界としての検証対象です。</summary>
    IProjectGateway Gateway => tested;

    /// <summary>既定の認証情報付き要求を観測でき、通常は空の一覧を受信するプロジェクトAPIクライアントを用意します。</summary>
    public ProjectApiClientTests()
    {
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        tested = new(client, "id-token");
        Arrange空の一覧応答();
    }

    /// <summary>登録応答に含まれる識別子が、返されたプロジェクトの Id に入ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト登録APIのJSON応答の識別子をモデルから取得できます()
    {
        ArrangeForプロジェクト登録APIのJSON応答の識別子をモデルから取得できます("development");

        var project = await tested.RegisterProjectAsync("開発");

        project.Id.Should().Be("development");
    }

    /// <summary>通常のプロジェクト名と指定した識別子を持つ登録結果を返します。</summary>
    /// <param name="id">登録結果の JSON に含め、プロジェクトモデルへ復元されることを確認する識別子。</param>
    void ArrangeForプロジェクト登録APIのJSON応答の識別子をモデルから取得できます(string id) =>
        handler.RespondWithJson(new { name = "開発", id }, HttpStatusCode.Created);

    /// <summary>プロジェクト登録APIへ認証付きPOSTで名前をJSONで送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト登録APIへ認証付きPOSTで名前をJSONで送ります()
    {
        var request = ArrangeForプロジェクト登録APIへ認証付きPOSTで名前をJSONで送ります();

        await tested.RegisterProjectAsync("開発");

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, "/api/projects", "Bearer id-token", Times.Once());
        var (mediaType, body) = await request;
        mediaType.Should().Be("application/json");
        JsonSerializer.Deserialize<Dictionary<string, string>>(body).Should().Contain("name", "開発");
    }

    /// <summary>登録要求のメディアタイプと本文を捕捉し、確認用に返すタスクを用意します。</summary>
    /// <returns>登録要求の本文が到着した時点で、そのメディアタイプと内容を返すタスク。</returns>
    Task<(string? MediaType, string Body)> ArrangeForプロジェクト登録APIへ認証付きPOSTで名前をJSONで送ります() =>
        handler.RespondWithJsonCapturingContent(new { name = "開発" }, HttpStatusCode.Created);

    /// <summary>登録要求に指定した名前と応答の名前が異なる場合でも、応答の名前を持つプロジェクトが返ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト登録APIのJSON応答は要求名と異なっても応答の名前を持つプロジェクトへ変換します()
    {
        handler.RespondWithJson(new { name = "登録済み" }, HttpStatusCode.Created);

        Project 受信したプロジェクト = await tested.RegisterProjectAsync("開発");

        受信したプロジェクト.Should().BeEquivalentTo(new Project("登録済み"));
    }

    /// <summary>プロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します()
    {
        ArrangeForプロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します(HttpStatusCode.Unauthorized);

        var 操作 = () => tested.RegisterProjectAsync("開発");
        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>通常のプロジェクト名を含む登録応答に指定したHTTP状態を設定します。</summary>
    /// <param name="statusCode">登録要求に対し返す HTTP ステータス。</param>
    void ArrangeForプロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します(HttpStatusCode statusCode) =>
        handler.RespondWithJson(new { name = "開発" }, statusCode);

    /// <summary>プロジェクト登録APIのJSON応答に名前がないとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト登録APIのJSON応答に名前がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { }, HttpStatusCode.Created);

        var 操作 = () => tested.RegisterProjectAsync("開発");
        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>本人情報の取得 API に認証付き GET を送り、本人の全プロジェクトを名前と識別子から復元します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証付きの本人情報取得APIのJSONから本人の全プロジェクトを識別子と名前で復元できます()
    {
        handler.RespondWithJson(new
        {
            projects = new[] { new { id = "development", name = "開発" }, new { id = "research", name = "調査" } }
        });

        var projects = await tested.GetProjectsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/me", "Bearer id-token", Times.Once());
        projects.Should().BeEquivalentTo(
            [new Project("開発", "development"), new Project("調査", "research")],
            it => it.WithStrictOrdering());
    }

    /// <summary>本人情報の projects 配列が空でも一覧取得は成功し、空の一覧を返すことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "07-本人取得-09 本人情報の空のプロジェクト一覧は未検証です。Blazorで本人情報のprojects配列が空の場合を確認するときに解除します。")]
    public async Task 本人情報取得APIのJSON応答のprojectsが空配列の場合も空のプロジェクト一覧を取得できます()
    {
        handler.RespondWithJson(new { projects = Array.Empty<object>() });

        var projects = await tested.GetProjectsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/me", "Bearer id-token", Times.Once());
        projects.Should().BeEmpty();
    }

    /// <summary>一覧応答の各プロジェクトの識別子を、サーバーの応答順で取得できることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人情報取得APIのJSON応答順で識別子を各モデルから取得できます()
    {
        handler.RespondWithJson(new { projects = new[] { new { name = "開発", id = "development" }, new { name = "調査", id = "research" } } });

        var projects = await tested.GetProjectsAsync();

        projects.Select(it => it.Id).Should().Equal("development", "research");
    }

    /// <summary>本人情報取得APIへ認証情報を送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人情報取得APIへ認証情報を送ります()
    {
        await tested.GetProjectsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/me", "Bearer id-token", Times.Once());
    }

    /// <summary>本人情報取得APIのJSON応答を順序を保ってプロジェクト一覧へ変換します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人情報取得APIのJSON応答を順序を保ってプロジェクト一覧へ変換します()
    {
        handler.RespondWithJson(new { projects = new[] { new { name = "開発" }, new { name = "調査" } } });

        var projects = await tested.GetProjectsAsync();

        projects.Should().BeEquivalentTo([new Project("開発"), new Project("調査")], it => it.WithStrictOrdering());
    }

    /// <summary>本人情報取得APIのprojectsの空のJSON配列は空の一覧になります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人情報取得APIのprojectsの空のJSON配列は空の一覧になります()
    {
        var projects = await tested.GetProjectsAsync();

        projects.Should().BeEmpty();
    }

    /// <summary>本人情報取得APIが認証を拒否すると再ログインが必要なことを通知します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人情報取得APIが認証を拒否すると再ログインが必要なことを通知します()
    {
        Arrange空の一覧応答(HttpStatusCode.Unauthorized);
        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>本人情報のJSON応答にprojectsがない場合、一覧を読み取れずJsonExceptionが発生することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人情報取得APIのJSON応答にprojectsがないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { });

        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>本人情報取得APIのJSON応答にnullの要素があるとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人情報取得APIのJSON応答にnullの要素があるとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { projects = new object?[] { null } });

        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>本人情報取得APIのJSON応答に名前がないとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人情報取得APIのJSON応答に名前がないとJsonExceptionが発生します()
    {
        Arrange名前がない一覧のJSON応答();
        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>HTTPクライアントの一覧取得では、HTTPの失敗ステータスを持つ例外がそのまま伝わることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task HTTPクライアントの一覧取得ではHTTPエラーをそのまま受け取れます()
    {
        Arrange空の一覧応答(HttpStatusCode.Forbidden);

        var 操作 = () => tested.GetProjectsAsync();

        (await 操作.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>画面の一覧取得境界ではHTTPエラーを一覧取得失敗に分類し、原因を保持します。</summary>
    /// <param name="statusCode">一覧取得失敗に変換され、原因の例外に保持されることを期待する HTTP ステータス。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task 一覧取得のHTTPエラーを画面向けの一覧取得失敗として伝えます(HttpStatusCode statusCode)
    {
        Arrange空の一覧応答(statusCode);

        var 操作 = () => Gateway.GetProjectsAsync();

        (await 操作.Should().ThrowAsync<ProjectListUnavailableException>()).Which.InnerException
            .Should().BeOfType<HttpRequestException>().Which.StatusCode.Should().Be(statusCode);
    }

    /// <summary>応答を受け取る前のHTTP通信失敗も一覧取得失敗に分類します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧取得の通信失敗を画面向けの一覧取得失敗として伝えます()
    {
        var error = ArrangeFor一覧取得の通信失敗を画面向けの一覧取得失敗として伝えます();

        var 操作 = () => Gateway.GetProjectsAsync();

        (await 操作.Should().ThrowAsync<ProjectListUnavailableException>()).Which.InnerException.Should().BeSameAs(error);
    }

    /// <summary>一覧取得の通信が応答受信前に失敗する前提を用意します。</summary>
    /// <returns>一覧取得を失敗させる通信例外。呼び出し側で原因の同一性を確認できます。</returns>
    HttpRequestException ArrangeFor一覧取得の通信失敗を画面向けの一覧取得失敗として伝えます()
    {
        var error = new HttpRequestException();
        handler.RespondWith(() => throw error);
        return error;
    }

    /// <summary>画面用の一覧取得境界でも成功時にプロジェクト一覧へ変換します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧取得に成功すると画面用の境界からもJSON応答をプロジェクト一覧に変換して返します()
    {
        ArrangeFor一覧取得に成功すると画面用の境界からもJSON応答をプロジェクト一覧に変換して返します();

        var projects = await Gateway.GetProjectsAsync();

        projects.Should().BeEquivalentTo([new Project("開発", "development")]);
    }

    /// <summary>通常のプロジェクト一件を含む一覧応答を用意します。</summary>
    void ArrangeFor一覧取得に成功すると画面用の境界からもJSON応答をプロジェクト一覧に変換して返します() =>
        handler.RespondWithJson(new { projects = new[] { new { name = "開発", id = "development" } } });

    /// <summary>画面用の一覧取得境界で認証切れは通常の一覧取得失敗に変換しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧取得の認証切れは画面用の境界でも再認証として伝えます()
    {
        Arrange空の一覧応答(HttpStatusCode.Unauthorized);

        var 操作 = () => Gateway.GetProjectsAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>画面用の一覧取得境界でもJSONの読み取り失敗はJSON例外として伝えます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 名前がない一覧のJSONは画面用の境界でもJsonExceptionとして伝えます()
    {
        Arrange名前がない一覧のJSON応答();

        var 操作 = () => Gateway.GetProjectsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>このテストケースが所有するHTTPクライアントを解放します。</summary>
    public void Dispose() => client.Dispose();

    /// <summary>プロジェクトを含まない一覧の応答に指定したHTTP状態を設定します。</summary>
    /// <param name="statusCode">空の一覧を本文とする応答の HTTP ステータス。省略時は正常な一覧取得。</param>
    void Arrange空の一覧応答(HttpStatusCode statusCode = HttpStatusCode.OK) =>
        handler.RespondWithJson(new { projects = Array.Empty<object>() }, statusCode);

    /// <summary>JSONの必須項目である名前がないプロジェクトを一件含む一覧応答を用意します。</summary>
    void Arrange名前がない一覧のJSON応答() =>
        handler.RespondWithJson(new { projects = new[] { new { } } });
}
