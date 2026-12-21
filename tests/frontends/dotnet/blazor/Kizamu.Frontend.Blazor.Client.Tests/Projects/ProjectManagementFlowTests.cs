using System.Collections.Immutable;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

using static TimeRecords.TimeRecordGatewayMocks;

/// <summary>管理画面で選んだ対象への更新要求と、アーカイブ後に開始できるプロジェクトを確認します。</summary>
public sealed class ProjectManagementFlowTests : IDisposable
{
    /// <summary>名前変更・アーカイブの対象となる登録済みプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>アーカイブ後も記録先として使えるプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");
    /// <summary>各ケースで独立したログイン画面と操作対象を提供する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>実際のログインを経由せずに認証結果を通知するボタンの代役です。</summary>
    readonly GoogleSignInButtonMock google = new();
    /// <summary>プロジェクトの一覧・変更要求だけを受け取るテスト用クライアントです。</summary>
    readonly HttpClient client;
    /// <summary>画面が新規記録の開始を要求したプロジェクトを確認する記録サービスです。</summary>
    readonly Mock<ITimeRecordGateway> 記録サービス = 一覧を返す記録サービスを用意する([]);
    /// <summary>一覧取得を除くプロジェクト更新の宛先・方法と、送信時に読み取ったJSON本文です。</summary>
    readonly List<(HttpMethod Method, string Path, JsonNode? Body)> 変更要求 = [];

    /// <summary>開発と調査を登録済みで、まだ記録していない利用者のログイン環境を用意します。</summary>
    public ProjectManagementFlowTests()
    {
        var handler = HttpMessageHandlerMocks.Create();
        handler.RespondWith(プロジェクトAPIの応答を返す);
        client = new(handler.Object) { BaseAddress = new("https://localhost/") };
        context.Services.AddSingleton(client);
        context.Services.AddSingleton(google.Object);
        context.Services.AddProjectGatewayFactory();
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(_ => 記録サービス.Object);
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        context.ComponentFactories.AddStub<HealthStatusView>();
    }

    /// <summary>管理画面の保存操作で、選んだプロジェクトと入力した名前がプロジェクトサービスに渡されます。</summary>
    /// <returns>保存操作と名前変更要求の確認が完了するまでのタスク。</returns>
    [Fact]
    public async Task 管理画面で名前を変更すると選んだプロジェクトと新しい名前で変更を要求します()
    {
        var (tested, gateway) = await Arrange名前変更が成功するログイン済み記録画面();
        await ボタン(tested, "プロジェクト管理").ClickAsync(new());
        await ボタン(tested, "開発の名前を変更").ClickAsync(new());
        tested.Find("[role=dialog] input").Change("製品開発");

        await ボタン(tested, "保存").ClickAsync(new());

        名前変更要求を確認する(gateway, 開発, "製品開発", Times.Once());
    }

    /// <summary>管理画面で名前変更の対象を切り替えた後の保存操作が、切り替え先のプロジェクトと新しく入力した名前による要求につながります。</summary>
    /// <returns>対象切替後の保存操作と名前変更要求の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-画面-18 名前変更の対象を切り替えた後の保存操作と変更要求の接続が未検証です。対象切替後の状態と保存要求の直接契約を確認した後、画面からの接続を検証する工程で解除します。")]
    public async Task 管理画面で名前変更の対象を切り替えて保存すると切り替え先と新しく入力した名前で変更を要求します()
    {
        var (tested, gateway) = await Arrange名前変更が成功するログイン済み記録画面();
        await ボタン(tested, "プロジェクト管理").ClickAsync(new());
        await ボタン(tested, "開発の名前を変更").ClickAsync(new());
        tested.Find("[role=dialog] input").Change("製品開発");
        await ボタン(tested, "調査の名前を変更").ClickAsync(new());
        tested.Find("[role=dialog] input").Change("市場調査");

        await ボタン(tested, "保存").ClickAsync(new());

        名前変更要求を確認する(gateway, 調査, "市場調査", Times.Once());
    }

    /// <summary>選択したプロジェクトと入力された名前による名前変更要求が期待回数だけ行われたことを確認します。</summary>
    /// <param name="gateway">名前変更を観測するプロジェクトサービス。</param>
    /// <param name="project">選択したプロジェクト。</param>
    /// <param name="name">入力した新しい名前。</param>
    /// <param name="times">指定された変更要求と全変更要求に期待する回数。</param>
    static void 名前変更要求を確認する(IProjectGateway gateway, Project project, string name, Times times)
    {
        var mock = Mock.Get(gateway);
        mock.Verify(it => it.RenameProjectAsync(It.Is<Project>(target => target.Id == project.Id && target.Name == project.Name), name), times);
        mock.Verify(it => it.RenameProjectAsync(It.IsAny<Project>(), It.IsAny<string>()), times);
    }

    /// <summary>名前変更の下書きを入力している間も、未指定の記録を開始する操作ができます。</summary>
    /// <returns>名前変更の入力と記録開始結果の表示の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-画面-16 名前変更中の記録操作との接続が未検証です。編集中も記録を開始できることを独立して確認する工程で解除します。")]
    public async Task プロジェクト名を編集中も記録を開始できます()
    {
        var tested = await ArrangeForプロジェクト名を編集中も記録を開始できます();
        await ボタン(tested, "プロジェクト管理").ClickAsync(new());
        await ボタン(tested, "開発の名前を変更").ClickAsync(new());
        tested.Find("[role=dialog][aria-label='プロジェクトの名前を変更'] input").Change("製品開発");
        tested.WaitForAssertion(() => ボタン(tested, "記録を開始").HasAttribute("disabled").Should().BeFalse());

        await ボタン(tested, "記録を開始").ClickAsync(new());

        tested.WaitForAssertion(() => tested.FindAll("button").Should().ContainSingle(it => it.TextContent.Trim() == "記録を終了"));
    }

    /// <summary>二つの登録済みプロジェクトがあり、未指定の記録開始が成功するログイン済み画面を用意します。</summary>
    /// <returns>ログイン後の記録画面を返すタスク。</returns>
    Task<IRenderedComponent<Client.App>> ArrangeForプロジェクト名を編集中も記録を開始できます()
    {
        記録サービス.Setup(it => it.StartTimeRecordAsync())
            .ReturnsAsync(() => TimeRecord.Start(context.Services.GetRequiredService<TimeProvider>().GetUtcNow()));
        return Arrangeログインした記録画面();
    }

    /// <summary>個別のアーカイブボタンから選んだ開発プロジェクトだけに要求が届きます。</summary>
    /// <returns>アーカイブ操作と送信先の確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-画面-03 管理画面のアーカイブは未実装です。選んだ対象へのアーカイブ要求を確認するRedで解除します。")]
    public async Task 管理画面でアーカイブを選ぶとそのプロジェクトのアーカイブを要求します()
    {
        var tested = await Arrangeログインした記録画面();
        await ボタン(tested, "プロジェクト管理").ClickAsync(new());

        await ボタン(tested, "開発をアーカイブ").ClickAsync(new());

        var request = 変更要求.Should().ContainSingle().Which;
        request.Method.Should().Be(HttpMethod.Post);
        request.Path.Should().Be("/api/projects/development/archive");
    }

    /// <summary>二つの記録先から開発をアーカイブすると、調査だけで新規記録を開始できます。</summary>
    /// <returns>アーカイブ前後の開始候補と調査への開始要求を確認するまでのタスク。</returns>
    [Fact(Skip = "06-画面-11 開始候補への反映は未実装です。プロジェクト別の記録開始とアーカイブの接続後に候補を確認するRedで解除します。")]
    public async Task 開発をアーカイブすると新規記録の候補から開発が外れ調査で記録を開始できます()
    {
        var tested = await ArrangeFor開発をアーカイブすると新規記録の候補から開発が外れ調査で記録を開始できます();
        新規記録の候補(tested).Should().Equal("開発", "調査");
        タブ(tested, "開発").Click();
        tested.WaitForAssertion(() => 操作できる開始ボタン(tested, "開発").Should().NotBeNull());

        await ボタン(tested, "プロジェクト管理").ClickAsync(new());
        await ボタン(tested, "開発をアーカイブ").ClickAsync(new());

        変更要求.Should().ContainSingle(it => it.Method == HttpMethod.Post && it.Path == "/api/projects/development/archive");
        tested.WaitForAssertion(() => 操作できる開始ボタン(tested, "開発").Should().BeNull());
        新規記録の候補(tested).Should().Equal("調査");
        タブ(tested, "調査").Click();
        await ボタン(tested, "記録を開始").ClickAsync(new());
        開始要求を確認する(調査, Times.Once());
    }

    /// <summary>調査への新規記録の開始が成功するログイン済みの記録画面を用意します。</summary>
    /// <returns>両プロジェクトを表示した記録画面を返すタスク。</returns>
    Task<IRenderedComponent<Client.App>> ArrangeFor開発をアーカイブすると新規記録の候補から開発が外れ調査で記録を開始できます()
    {
        記録サービス.Setup(it => it.StartTimeRecordAsync(It.Is<Project>(project => project.Id == 調査.Id)))
            .ReturnsAsync(TimeRecord.Start(context.Services.GetRequiredService<TimeProvider>().GetUtcNow(), 調査));
        return Arrangeログインした記録画面();
    }

    /// <summary>指定されたプロジェクトに記録の開始が要求された回数を確認します。</summary>
    /// <param name="project">同じ識別子を持つ要求を確認する記録先。</param>
    /// <param name="times">期待する開始要求の回数。</param>
    void 開始要求を確認する(Project project, Times times) =>
        記録サービス.Verify(it => it.StartTimeRecordAsync(It.Is<Project>(target => target.Id == project.Id)), times);

    /// <summary>現在の画面で選択して開始ボタンを操作できる登録済みプロジェクトを調べます。</summary>
    /// <param name="tested">候補を調べるログイン済みの画面。調査中にタブを切り替えます。</param>
    /// <returns>タブの有無にかかわらず、現在記録を開始できるプロジェクト名だけを返します。</returns>
    static List<string> 新規記録の候補(IRenderedComponent<Client.App> tested)
    {
        List<string> candidates = [];
        foreach (var name in new[] { "開発", "調査" })
        {
            if (!tested.FindAll("[role=tab]").Any(it => it.TextContent.Contains(name, StringComparison.Ordinal)))
                continue;

            タブ(tested, name).Click();
            if (操作できる開始ボタン(tested, name) is not null)
                candidates.Add(name);
        }
        return candidates;
    }

    /// <summary>タブを切り替えず、指定したプロジェクトの表示領域から操作可能な開始ボタンを探します。</summary>
    /// <param name="tested">ログイン済みの画面。</param>
    /// <param name="name">記録先のプロジェクト名。</param>
    /// <returns>指定したプロジェクトで開始できる場合はそのボタン、それ以外はnull。</returns>
    static IElement? 操作できる開始ボタン(IRenderedComponent<Client.App> tested, string name) =>
        tested.FindAll("[role=tab][aria-selected=true]").Any(it => it.TextContent.Contains(name, StringComparison.Ordinal))
            ? tested.FindAll("[role=tabpanel]:not([hidden]):not([aria-hidden=true]) button:not([disabled]):not([aria-disabled=true])")
                .FirstOrDefault(it => it.TextContent.Trim() == "記録を開始")
            : null;

    /// <summary>状態表示が付いた場合にも名前から対象プロジェクトのタブを探します。</summary>
    /// <param name="tested">ログイン済みの画面。</param>
    /// <param name="name">タブに表示されるプロジェクト名。</param>
    /// <returns>指定された名前を含む一つのタブ。</returns>
    static IElement タブ(IRenderedComponent<Client.App> tested, string name) =>
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains(name, StringComparison.Ordinal));

    /// <summary>画面で表示された操作名か、ボタンの読み上げ名で対象を探します。</summary>
    /// <param name="tested">ログイン済みの画面。</param>
    /// <param name="name">操作するボタンの名前。</param>
    /// <returns>指定した操作を提供する一つのボタン。</returns>
    static IElement ボタン(IRenderedComponent<Client.App> tested, string name) =>
        tested.FindAll("button").Single(it => (it.GetAttribute("aria-label") ?? it.TextContent.Trim()) == name);

    /// <summary>プロジェクトの一覧を返し、変更要求があれば送信内容を記録して成功を返します。</summary>
    /// <param name="request">実際のプロジェクト通信から届いた要求。</param>
    /// <param name="cancellationToken">要求本文の読み取りを中止するためのトークン。</param>
    /// <returns>一覧取得ではアーカイブ後の変更も反映した一覧、更新では成功の応答を返すタスク。</returns>
    async Task<HttpResponseMessage> プロジェクトAPIの応答を返す(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri?.AbsolutePath ?? string.Empty;
        if (request.Method == HttpMethod.Get && path == "/api/projects")
        {
            var archived = 変更要求.Any(it => it.Method == HttpMethod.Post && it.Path == "/api/projects/development/archive");
            Project[] projects = archived ? [調査] : [調査, 開発];
            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(projects.Select(it => new { id = it.Id, name = it.Name })),
            };
        }

        var body =
            request.Content is null || request.Content.Headers.ContentLength == 0
                ? null
                : await request.Content.ReadFromJsonAsync<JsonNode>(cancellationToken);
        変更要求.Add((request.Method, path, body));
        return new(HttpStatusCode.NoContent);
    }

    /// <summary>描画環境とプロジェクト用のHTTPクライアントを解放します。</summary>
    public void Dispose()
    {
        context.Dispose();
        client.Dispose();
    }

    /// <summary>開発と調査を持ち、名前変更が成功するプロジェクトサービスでログインした画面を用意します。</summary>
    /// <returns>ログイン済みの画面と名前変更を確認するプロジェクトサービスを返すタスク。</returns>
    async Task<(IRenderedComponent<Client.App> Tested, IProjectGateway Gateway)>
        Arrange名前変更が成功するログイン済み記録画面()
    {
        var gateway = ProjectGatewayMocks.CreateWithListResponse(Task.FromResult<ImmutableArray<Project>>([調査, 開発]));
        Mock.Get(gateway).Setup(it => it.RenameProjectAsync(It.IsAny<Project>(), It.IsAny<string>())).Returns(Task.CompletedTask);
        context.Services.Replace(ServiceDescriptor.Singleton<Func<string, IProjectGateway>>(_ => gateway));
        return (await Arrangeログインした記録画面(), gateway);
    }

    /// <summary>画面に認証結果を渡し、両方のプロジェクトを読み込んだ状態にします。</summary>
    /// <returns>開発・調査を取得したログイン済みの画面を返すタスク。</returns>
    async Task<IRenderedComponent<Client.App>> Arrangeログインした記録画面()
    {
        var tested = context.Render<Client.App>();
        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        tested.WaitForAssertion(() => tested.FindAll("[role=tab]").Should().Contain(it => it.TextContent.Contains("開発", StringComparison.Ordinal)));
        return tested;
    }
}
