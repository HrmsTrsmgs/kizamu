using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.Projects;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;
using Moq.Protected;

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

    /// <summary>固定のトークンとテスト用のHTTPハンドラーでプロジェクトAPIクライアントを作ります。</summary>
    public ProjectApiClientTests()
    {
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        tested = new(client, "id-token");
    }

    /// <summary>登録応答に含まれる識別子が、返されたプロジェクトの Id に入ることを確かめます。</summary>
    [Fact]
    public async Task プロジェクト登録APIが返した識別子をモデルから取得できます()
    {
        handler.RespondWithJson(new { name = "開発", id = "development" }, HttpStatusCode.Created);

        var project = await tested.RegisterProjectAsync("開発");

        project.Id.Should().Be("development");
    }

    /// <summary>プロジェクト登録APIへ名前をJSONで送ります。</summary>
    [Fact]
    public async Task プロジェクト登録APIへ名前をJSONで送ります()
    {
        var request = CaptureRegistrationRequest();

        await tested.RegisterProjectAsync("開発");

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, "/api/projects", "Bearer id-token", Times.Once());
        var (mediaType, body) = await request;
        mediaType.Should().Be("application/json");
        JsonSerializer.Deserialize<Dictionary<string, string>>(body).Should().Contain("name", "開発");
    }

    /// <summary>登録要求に指定した名前と応答の名前が異なる場合でも、応答の名前を持つプロジェクトが返ることを確かめます。</summary>
    [Fact]
    public async Task プロジェクト登録APIの応答をプロジェクトへ変換します()
    {
        handler.RespondWithJson(new { name = "登録済み" }, HttpStatusCode.Created);

        Project 受信したプロジェクト = await tested.RegisterProjectAsync("開発");

        受信したプロジェクト.Should().BeEquivalentTo(new Project("登録済み"));
    }

    /// <summary>プロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します。</summary>
    [Fact]
    public async Task プロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します()
    {
        handler.RespondWithJson(new { name = "開発" }, HttpStatusCode.Unauthorized);

        var 操作 = () => tested.RegisterProjectAsync("開発");
        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>プロジェクト登録APIの応答に名前がないとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task プロジェクト登録APIの応答に名前がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { }, HttpStatusCode.Created);

        var 操作 = () => tested.RegisterProjectAsync("開発");
        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>一覧応答の各プロジェクトの識別子を、サーバーの応答順で取得できることを確かめます。</summary>
    [Fact]
    public async Task プロジェクト一覧APIが返した識別子を各モデルから取得できます()
    {
        handler.RespondWithJson(new[] { new { name = "開発", id = "development" }, new { name = "調査", id = "research" } });

        var projects = await tested.GetProjectsAsync();

        projects.Select(it => it.Id).Should().Equal("development", "research");
    }

    /// <summary>プロジェクト一覧APIへ認証情報を送ります。</summary>
    [Fact]
    public async Task プロジェクト一覧APIへ認証情報を送ります()
    {
        handler.RespondWithJson(Array.Empty<object>());

        await tested.GetProjectsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/projects", "Bearer id-token", Times.Once());
    }

    /// <summary>プロジェクト一覧APIの応答を順序を保ってプロジェクト一覧へ変換します。</summary>
    [Fact]
    public async Task プロジェクト一覧APIの応答を順序を保ってプロジェクト一覧へ変換します()
    {
        handler.RespondWithJson(new[] { new { name = "開発" }, new { name = "調査" } });

        var projects = await tested.GetProjectsAsync();

        projects.Should().BeEquivalentTo([new Project("開発"), new Project("調査")], it => it.WithStrictOrdering());
    }

    /// <summary>プロジェクト一覧APIの空の応答は空の一覧になります。</summary>
    [Fact]
    public async Task プロジェクト一覧APIの空の応答は空の一覧になります()
    {
        handler.RespondWithJson(Array.Empty<object>());

        var projects = await tested.GetProjectsAsync();

        projects.Should().BeEmpty();
    }

    /// <summary>プロジェクト一覧APIが認証を拒否すると再ログインが必要なことを通知します。</summary>
    [Fact]
    public async Task プロジェクト一覧APIが認証を拒否すると再ログインが必要なことを通知します()
    {
        handler.RespondWithJson(Array.Empty<object>(), HttpStatusCode.Unauthorized);
        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    /// <summary>プロジェクト一覧APIの応答に名前がないとJsonExceptionが発生します。</summary>
    [Fact]
    public async Task プロジェクト一覧APIの応答に名前がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new[] { new { } });
        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    /// <summary>このテストケースが所有するHTTPクライアントを解放します。</summary>
    public void Dispose() => client.Dispose();

    /// <summary>登録要求のメディアタイプと本文を捕捉し、確認用に返すタスクを用意します。</summary>
    Task<(string? MediaType, string Body)> CaptureRegistrationRequest()
    {
        var captured = new TaskCompletionSource<(string?, string)>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns(
                async (HttpRequestMessage request, CancellationToken cancellationToken) =>
                {
                    var content = request.Content ?? throw new InvalidOperationException("Registration requires request content.");
                    captured.SetResult((content.Headers.ContentType?.MediaType, await content.ReadAsStringAsync(cancellationToken)));
                    return new(HttpStatusCode.Created) { Content = JsonContent.Create(new { name = "開発" }) };
                });
        return captured.Task;
    }
}
