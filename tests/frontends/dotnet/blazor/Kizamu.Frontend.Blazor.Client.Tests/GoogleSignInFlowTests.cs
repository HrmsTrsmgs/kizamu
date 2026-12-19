using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Moq.Protected;

namespace Kizamu.Frontend.Blazor.Client.Tests;

/// <summary>ログイン時に受け取ったIDトークンが初回一覧取得のHTTP要求に届くまでの接続を検証します。</summary>
public sealed class GoogleSignInFlowTests : IDisposable
{
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>JavaScriptを起動せずに描画要求と認証結果の通知を扱うボタンの代役です。</summary>
    readonly GoogleSignInButtonMock google = new();
    /// <summary>指定したAPI応答を返し、実際に送られたHTTP要求を検証するためのハンドラーです。</summary>
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    /// <summary>テストケースが所有し、終了時に解放するHTTPクライアントです。</summary>
    readonly HttpClient client;

    /// <summary>初回アクセス時に描画するアプリの画面です。</summary>
    IRenderedComponent<Client.App> Tested => field ??= context.Render<Client.App>();

    /// <summary>ログイン後の記録一覧HTTP要求を観測できる画面の前提を用意します。</summary>
    public GoogleSignInFlowTests()
    {
        handler.RespondWithJson<object[]>([]);
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        context.Services.AddSingleton(client);
        context.Services.AddSingleton(google.Object);
        context.Services.AddTimeRecordGatewayFactory();
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => ProjectGatewayMocks.Create());
        context.ComponentFactories.AddStub<HealthStatusView>();
    }

    /// <summary>初回とログアウト後の再ログインのそれぞれで受け取ったIDトークンをBearer認証で送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回とログアウト後の再ログインでそれぞれのIDトークンをBearer認証で送ります()
    {
        await Tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        Tested.WaitForAssertion(
            () => handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer google-id-token", Times.Once()));

        handler.Invocations.Clear();
        Tested.FindAll("button").Single(it => it.TextContent == "ログアウト").Click();
        Tested.WaitForAssertion(() => google.ShouldHaveReceivedRenderRequest(Times.Exactly(2)));
        await Tested.InvokeAsync(() => google.NotifyCredentialAsync("next-id-token"));

        Tested.WaitForAssertion(
            () => handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/api/time-records", "Bearer next-id-token", Times.Once()));
    }

    /// <summary>ログイン時の本人情報から本人のプロジェクトをタブに表示し、旧一覧APIにはGETを送らないことを確認します。</summary>
    /// <returns>ログイン後のタブ表示とHTTP要求の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "07-本人取得-11 本人情報取得と画面の接続は未検証です。Blazorのログイン後にGET /api/meの応答からタブが表示されることを確認するときに解除します。")]
    public async Task ログインすると本人情報のプロジェクトがタブに表示され旧一覧APIは呼び出しません()
    {
        Arrange本人情報と空の記録一覧(new
        {
            projects = new[] { new { id = "development", name = "開発" }, new { id = "research", name = "調査" } },
        });

        await Tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));

        Tested.WaitForAssertion(
            () => Tested.FindAll("[role=tab]").Select(it => it.TextContent).Should().Equal("未指定", "開発", "調査"));
        ShouldHaveReceivedRequest(HttpMethod.Get, "/api/me", "Bearer google-id-token", Times.AtLeastOnce());
        ShouldHaveReceivedRequest(HttpMethod.Get, "/api/projects", null, Times.Never());
    }

    /// <summary>指定した本人情報と空の記録一覧をHTTPで返す画面を用意します。</summary>
    /// <param name="user">本人情報APIが返すJSON本文。</param>
    void Arrange本人情報と空の記録一覧(object user)
    {
        context.Services.AddProjectGatewayFactory();
        handler.RespondWith(
            (request, _) => Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = request.RequestUri?.AbsolutePath switch
                    {
                        "/api/me" => JsonContent.Create(user),
                        "/api/time-records" => JsonContent.Create(Array.Empty<object>()),
                        _ => throw new InvalidOperationException("本人情報と記録一覧以外の要求を受け取りました。"),
                    },
                }));
    }

    /// <summary>指定したHTTP要求が期待回数送られたことを確認します。</summary>
    /// <param name="method">期待するHTTPメソッド。</param>
    /// <param name="path">期待する要求先のパス。</param>
    /// <param name="authorization">期待する認証ヘッダー。nullの場合は認証を条件に含めません。</param>
    /// <param name="times">条件に一致する要求の期待回数。</param>
    void ShouldHaveReceivedRequest(HttpMethod method, string path, string? authorization, Times times) =>
        handler.Protected().Verify(
            "SendAsync", times,
            ItExpr.Is<HttpRequestMessage>(it => it.Method == method && it.RequestUri != null
                && it.RequestUri.AbsolutePath == path && (authorization == null
                    || it.Headers.Authorization != null && it.Headers.Authorization.ToString() == authorization)),
            ItExpr.IsAny<CancellationToken>());

    /// <summary>別々の一覧APIから受け取ったプロジェクトと記録を、並び順に依存せず所属で対応付けます。</summary>
    /// <returns>ログイン、タブ選択と一覧表示の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "07-接続-05 一覧の所属と画面の接続は未検証です。Blazorの通信クライアントを通したタブ別表示を確認するときに解除します。")]
    public async Task ログイン後にタブを選ぶと一覧のprojectIdが選んだプロジェクトと一致する記録だけが表示されます()
    {
        var 調査の開始時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
        // プロジェクト一覧の「開発、調査」と逆の順で記録を返します。
        ArrangeForログイン後にタブを選ぶと一覧のprojectIdが選んだプロジェクトと一致する記録だけが表示されます(
            "research", "development", 調査の開始時刻);

        await Tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        調査タブを選ぶ();

        Tested.WaitForAssertion(
            () => Tested.FindAll("[aria-label='作業記録一覧'] li time")
                .Select(it => DateTimeOffset.Parse(it.GetAttribute("datetime") ?? string.Empty, CultureInfo.InvariantCulture))
                .Should().Equal(調査の開始時刻));
    }

    /// <summary>指定した順で二件の記録を返し、未指定の記録も含めます。</summary>
    /// <param name="firstProjectId">一件目の記録の所属先。</param>
    /// <param name="secondProjectId">二件目の記録の所属先。</param>
    /// <param name="researchStart">選択した調査タブの一覧で他の二件と区別する開始時刻。</param>
    void ArrangeForログイン後にタブを選ぶと一覧のprojectIdが選んだプロジェクトと一致する記録だけが表示されます(
        string firstProjectId, string secondProjectId, DateTimeOffset researchStart) =>
        Arrangeプロジェクトと記録の一覧(
            [
                new { id = Guid.NewGuid(), startedAt = researchStart, endedAt = (DateTimeOffset?)null, projectId = firstProjectId },
                new { id = Guid.NewGuid(), startedAt = "2026-08-01T09:00:00Z", endedAt = (DateTimeOffset?)null, projectId = secondProjectId },
                new { id = Guid.NewGuid(), startedAt = "2026-08-01T08:00:00Z", endedAt = (DateTimeOffset?)null },
            ]);

    /// <summary>選んだタブの開始ボタンから、プロジェクトの識別子を含む開始要求が送られます。</summary>
    /// <returns>ログイン、開始操作と送信したJSONの検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-接続-07 タブからの開始要求は未検証です。Blazorの開始ボタンから送るJSONの所属を確認するときに解除します。")]
    public async Task プロジェクトタブで記録を開始すると選んだ識別子をJSONで送ります()
    {
        Arrangeプロジェクトと記録の一覧([]);
        await Tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        調査タブを選ぶ();
        Tested.WaitForAssertion(() => Tested.Find(".record-button").HasAttribute("disabled").Should().BeFalse());
        var request = ArrangeForプロジェクトタブで記録を開始すると選んだ識別子をJSONで送ります();

        await Tested.FindAll("button").Single(it => it.TextContent == "記録を開始").ClickAsync(new());

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Post, "/api/time-records/start", "Bearer google-id-token", Times.Once());
        request.IsCompletedSuccessfully.Should().BeTrue();
        var (mediaType, body) = await request;
        mediaType.Should().Be("application/json");
        JsonSerializer.Deserialize<Dictionary<string, string>>(body).Should().Contain("projectId", "research");
    }

    /// <summary>一覧取得後の要求だけを観測し、調査プロジェクトで開始した記録を返します。</summary>
    /// <returns>開始要求のメディアタイプと本文を受け取るタスク。</returns>
    Task<(string? MediaType, string Body)> ArrangeForプロジェクトタブで記録を開始すると選んだ識別子をJSONで送ります()
    {
        handler.Invocations.Clear();
        return handler.RespondWithJsonCapturingContent(
            new { id = Guid.NewGuid(), startedAt = "2026-08-01T11:00:00Z", endedAt = (DateTimeOffset?)null, projectId = "research" },
            HttpStatusCode.Created);
    }

    /// <summary>ログイン後に開発と調査の一覧、記録一覧をそれぞれの通信クライアントで取得できる画面を用意します。</summary>
    /// <param name="records">記録一覧APIが返す、所属と時刻を含むJSONの各要素。</param>
    void Arrangeプロジェクトと記録の一覧(object[] records)
    {
        context.Services.AddProjectGatewayFactory();
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(DateTimeOffset.Parse("2026-08-01T11:00:00Z")));
        var projects = new[] { new { id = "development", name = "開発" }, new { id = "research", name = "調査" } };
        handler.RespondWith(
            (request, _) => Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = request.RequestUri?.AbsolutePath switch
                    {
                        "/api/projects" => JsonContent.Create(projects),
                        "/api/time-records" => JsonContent.Create(records),
                        _ => throw new InvalidOperationException("一覧以外の要求を受け取りました。"),
                    },
                }));
    }

    /// <summary>ログイン後のプロジェクト一覧が反映されるのを待ち、調査のタブを選択します。</summary>
    void 調査タブを選ぶ()
    {
        Tested.WaitForAssertion(
            () => Tested.FindAll("[role=tab]").Should().ContainSingle(it => it.TextContent.Contains("調査", StringComparison.Ordinal)));
        Tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal)).Click();
    }

    /// <summary>描画環境と認証付きの要求に使ったHTTPクライアントを解放します。</summary>
    public void Dispose()
    {
        context.Dispose();
        client.Dispose();
    }
}
