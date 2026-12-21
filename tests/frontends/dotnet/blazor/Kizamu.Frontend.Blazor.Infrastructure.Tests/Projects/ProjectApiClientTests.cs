using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.Projects;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.Projects;

/// <summary>登録・一覧APIへの認証付き要求、名前変更APIへの要求、応答のプロジェクトへの復元、認証切れや不正な応答の扱いを検証します。</summary>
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
        ArrangeJSON要求を捕捉する(() => new(HttpStatusCode.Created) { Content = JsonContent.Create(new { name = "開発" }) });

    /// <summary>名前変更APIに対象の識別子を含むPATCH要求を送信し、変更後の名前をJSON本文に含めます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト名前変更APIへ対象の識別子を指定してPATCHで新しい名前をJSONで送ります()
    {
        var request = Arrange名前変更成功時のJSON要求を捕捉する();

        await tested.RenameProjectAsync(new("開発", "development"), "製品開発");

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Patch, "/api/projects/development", Times.Once());
        var (_, body) = await request;
        JsonSerializer.Deserialize<Dictionary<string, string>>(body).Should().Contain("name", "製品開発");
    }

    /// <summary>名前変更APIへのPATCH要求にも、ログイン中の利用者のBearer認証情報を含めることを確かめます。</summary>
    /// <returns>名前変更要求の送信と認証情報の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-通信-03 名前変更APIへの認証情報の送信が未検証です。PATCH要求のBearer認証情報を直接確認する工程で解除します。")]
    public async Task プロジェクト名前変更APIへ認証情報を送ります()
    {
        handler.RespondWith(() => new(HttpStatusCode.NoContent));

        await tested.RenameProjectAsync(new("開発", "development"), "製品開発");

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Patch, "/api/projects/development", "Bearer id-token", Times.Once());
    }

    /// <summary>名前変更APIへ送信する本文をJSONとして扱うメディアタイプを指定することを確かめます。</summary>
    /// <returns>名前変更要求の送信と本文形式の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-通信-05 名前変更APIの要求のメディアタイプが未検証です。application/jsonが送られることを直接確認する工程で解除します。")]
    public async Task プロジェクト名前変更APIの要求本文はJSON形式として送られます()
    {
        var request = Arrange名前変更成功時のJSON要求を捕捉する();

        await tested.RenameProjectAsync(new("開発", "development"), "製品開発");

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Patch, "/api/projects/development", Times.AtLeastOnce());
        var (mediaType, _) = await request;
        mediaType.Should().Be("application/json");
    }

    /// <summary>名前変更APIがHTTP 401を返した場合、再ログインが必要なことを呼び出し元に通知します。</summary>
    /// <returns>名前変更要求と再認証の例外の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-通信-06 名前変更APIの認証切れに対する通知が未検証です。HTTP 401に対する再認証の公開契約を確認する工程で解除します。")]
    public async Task プロジェクト名前変更APIが認証を拒否すると再ログインが必要なことを通知します()
    {
        handler.RespondWith(() => new(HttpStatusCode.Unauthorized));

        var 操作 = () => tested.RenameProjectAsync(new("開発", "development"), "製品開発");

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Patch, "/api/projects/development", Times.AtLeastOnce());
    }

    /// <summary>HTTP 401以外の失敗ステータスの代表として名前変更APIがHTTP 404を返した場合、通常のHTTP要求の失敗として伝えます。</summary>
    /// <returns>名前変更要求と通常のHTTP要求の失敗の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-通信-08 名前変更APIの通常のHTTP応答失敗が未検証です。401以外の失敗ステータスの代表としてHTTP 404がHTTP要求の失敗として伝わることを確認する工程で解除します。")]
    public async Task プロジェクト名前変更APIがHTTPNotFoundを返すと通常の通信失敗として伝えます()
    {
        handler.RespondWith(() => new(HttpStatusCode.NotFound));

        var 操作 = () => tested.RenameProjectAsync(new("開発", "development"), "製品開発");

        await 操作.Should().ThrowAsync<HttpRequestException>();
        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Patch, "/api/projects/development", Times.AtLeastOnce());
    }

    /// <summary>名前変更要求の送信自体が失敗した場合、HTTP応答を受け取っていなくても通信失敗を呼び出し元に伝えます。</summary>
    /// <returns>名前変更要求の送信と通信失敗の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-通信-10 名前変更要求の送信自体の失敗が未検証です。応答前の通信失敗が呼び出し元へ伝わることを確認する工程で解除します。")]
    public async Task プロジェクト名前変更APIへの通信が応答前に失敗すると通信失敗を伝えます()
    {
        handler.RespondWith(() => throw new HttpRequestException());

        var 操作 = () => tested.RenameProjectAsync(new("開発", "development"), "製品開発");

        await 操作.Should().ThrowAsync<HttpRequestException>();
        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Patch, "/api/projects/development", Times.AtLeastOnce());
    }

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

    /// <summary>一覧応答の各プロジェクトの識別子を、サーバーの応答順で取得できることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧APIのJSON応答順で識別子を各モデルから取得できます()
    {
        handler.RespondWithJson(new[] { new { name = "開発", id = "development" }, new { name = "調査", id = "research" } });

        var projects = await tested.GetProjectsAsync();

        projects.Select(it => it.Id).Should().Equal("development", "research");
    }

    /// <summary>プロジェクト一覧APIへ認証情報を送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧APIへ認証情報を送ります()
    {
        await tested.GetProjectsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/projects", "Bearer id-token", Times.Once());
    }

    /// <summary>プロジェクト一覧APIのJSON応答を順序を保ってプロジェクト一覧へ変換します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧APIのJSON応答を順序を保ってプロジェクト一覧へ変換します()
    {
        handler.RespondWithJson(new[] { new { name = "開発" }, new { name = "調査" } });

        var projects = await tested.GetProjectsAsync();

        projects.Should().BeEquivalentTo([new Project("開発"), new Project("調査")], it => it.WithStrictOrdering());
    }

    /// <summary>プロジェクト一覧APIの空のJSON配列は空の一覧になります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧APIの空のJSON配列は空の一覧になります()
    {
        var projects = await tested.GetProjectsAsync();

        projects.Should().BeEmpty();
    }

    /// <summary>プロジェクト一覧APIが認証を拒否すると再ログインが必要なことを通知します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧APIが認証を拒否すると再ログインが必要なことを通知します()
    {
        Arrange空の一覧応答(HttpStatusCode.Unauthorized);
        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>プロジェクト一覧APIのJSON応答にnullの要素があるとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧APIのJSON応答にnullの要素があるとJsonExceptionが発生します()
    {
        handler.RespondWithJson<object?[]>([null]);

        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>プロジェクト一覧APIのJSON応答に名前がないとJsonExceptionが発生します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧APIのJSON応答に名前がないとJsonExceptionが発生します()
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
        handler.RespondWithJson(new[] { new { name = "開発", id = "development" } });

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
        handler.RespondWithJson(Array.Empty<object>(), statusCode);

    /// <summary>JSONの必須項目である名前がないプロジェクトを一件含む一覧応答を用意します。</summary>
    void Arrange名前がない一覧のJSON応答() =>
        handler.RespondWithJson(new[] { new { } });

    /// <summary>名前変更APIの成功応答と、送信されたJSON本文を確認する手段を用意します。</summary>
    /// <returns>変更要求の送信内容を返すタスク。</returns>
    Task<(string? MediaType, string Body)> Arrange名前変更成功時のJSON要求を捕捉する() =>
        ArrangeJSON要求を捕捉する(() => new(HttpStatusCode.NoContent));

    /// <summary>送信された要求のメディアタイプと本文を捕捉し、指定されたHTTP応答を返します。</summary>
    /// <param name="createResponse">要求ごとに返すHTTP応答の生成処理。</param>
    /// <returns>送信された要求のメディアタイプと本文を返すタスク。</returns>
    Task<(string? MediaType, string Body)> ArrangeJSON要求を捕捉する(Func<HttpResponseMessage> createResponse)
    {
        var captured = new TaskCompletionSource<(string?, string)>();
        handler.RespondWith(async (request, cancellationToken) =>
        {
            var content = request.Content ?? throw new InvalidOperationException("The request requires content.");
            captured.SetResult((content.Headers.ContentType?.MediaType, await content.ReadAsStringAsync(cancellationToken)));
            return createResponse();
        });
        return captured.Task;
    }
}
