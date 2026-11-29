using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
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
    public async Task プロジェクト登録APIへ名前を送ります()
    {
        string? body = null;
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns(async (HttpRequestMessage request, CancellationToken cancellationToken) =>
            {
                body = await request.Content!.ReadAsStringAsync(cancellationToken);
                return new(HttpStatusCode.Created) { Content = JsonContent.Create(new { name = "開発" }) };
            });

        await tested.RegisterProjectAsync("開発");

        handler.VerifyRequest(HttpMethod.Post, "/api/projects", "Bearer id-token", Times.Once());
        JsonNode.Parse(body!)!["name"]!.GetValue<string>().Should().Be("開発");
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

    public void Dispose() => client.Dispose();
}
