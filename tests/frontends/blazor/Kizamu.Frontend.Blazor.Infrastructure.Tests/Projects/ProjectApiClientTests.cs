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

public sealed class ProjectApiClientTests : IDisposable
{
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    readonly HttpClient client;
    readonly ProjectApiClient tested;

    public ProjectApiClientTests()
    {
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        tested = new(client, "id-token");
    }

    [Fact]
    public async Task プロジェクト登録APIが返した識別子をモデルから取得できます()
    {
        handler.RespondWithJson(new { name = "開発", id = "development" }, HttpStatusCode.Created);

        var project = await tested.RegisterProjectAsync("開発");

        project.Id.Should().Be("development");
    }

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

    [Fact]
    public async Task プロジェクト登録APIの応答をプロジェクトへ変換します()
    {
        handler.RespondWithJson(new { name = "登録済み" }, HttpStatusCode.Created);

        Project 受信したプロジェクト = await tested.RegisterProjectAsync("開発");

        受信したプロジェクト.Should().BeEquivalentTo(new Project("登録済み"));
    }

    [Fact]
    public async Task プロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します()
    {
        handler.RespondWithJson(new { name = "開発" }, HttpStatusCode.Unauthorized);

        var 操作 = () => tested.RegisterProjectAsync("開発");
        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    [Fact]
    public async Task プロジェクト登録APIの応答に名前がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new { }, HttpStatusCode.Created);

        var 操作 = () => tested.RegisterProjectAsync("開発");
        await 操作.Should().ThrowAsync<JsonException>();
    }

    [Fact]
    public async Task プロジェクト一覧APIが返した識別子を各モデルから取得できます()
    {
        handler.RespondWithJson(new[] { new { name = "開発", id = "development" }, new { name = "調査", id = "research" } });

        var projects = await tested.GetProjectsAsync();

        projects.Select(it => it.Id).Should().Equal("development", "research");
    }

    [Fact]
    public async Task プロジェクト一覧APIへ認証情報を送ります()
    {
        handler.RespondWithJson(Array.Empty<object>());

        await tested.GetProjectsAsync();

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/projects", "Bearer id-token", Times.Once());
    }

    [Fact]
    public async Task プロジェクト一覧APIの応答を順序を保ってプロジェクト一覧へ変換します()
    {
        handler.RespondWithJson(new[] { new { name = "開発" }, new { name = "調査" } });

        var projects = await tested.GetProjectsAsync();

        projects.Should().BeEquivalentTo([new Project("開発"), new Project("調査")], it => it.WithStrictOrdering());
    }

    [Fact]
    public async Task プロジェクト一覧APIの空の応答は空の一覧になります()
    {
        handler.RespondWithJson(Array.Empty<object>());

        var projects = await tested.GetProjectsAsync();

        projects.Should().BeEmpty();
    }

    [Fact]
    public async Task プロジェクト一覧APIが認証を拒否すると再ログインが必要なことを通知します()
    {
        handler.RespondWithJson(Array.Empty<object>(), HttpStatusCode.Unauthorized);
        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
    }

    [Fact]
    public async Task プロジェクト一覧APIの応答に名前がないとJsonExceptionが発生します()
    {
        handler.RespondWithJson(new[] { new { } });
        var 操作 = () => tested.GetProjectsAsync();

        await 操作.Should().ThrowAsync<JsonException>();
    }

    public void Dispose() => client.Dispose();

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
