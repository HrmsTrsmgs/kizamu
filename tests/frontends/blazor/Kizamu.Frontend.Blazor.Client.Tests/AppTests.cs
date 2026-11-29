using System.Collections.Immutable;
using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Presentation.Health;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

using static TimeRecords.TimeRecordGatewayMocks;

public sealed class AppTests : IDisposable
{
    static readonly TimeRecord 未終了の記録 = new(Guid.Parse("019cde5b-4c00-7000-8000-000000000001"), DateTimeOffset.Parse("2026-08-01T09:00:00Z"), null);
    readonly BunitContext context = new();
    readonly GoogleSignInButtonMock google = new();
    readonly Mock<ITimeRecordGateway> 記録サービス = 一覧を返す記録サービスを用意する([]);

    IRenderedComponent<Client.App> Tested => field ??= context.Render<Client.App>();

    public AppTests()
    {
        context.Services.AddSingleton(google.Object);
        context.Services.AddSingleton(new HealthStatusViewModel(HealthGatewayMocks.CreateWithResponse(Task.FromResult(true))));
        context.Services.AddTimeRecordGatewayFactory();
        記録サービスの生成を設定する(_ => 記録サービス.Object);
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(未終了の記録.StartedAt));
    }

    [Fact]
    public void 未ログイン時は記録画面を表示しません()
    {
        Tested.FindAll(".recorder-panel").Should().BeEmpty();
        Tested.FindAll("ul[aria-label='作業記録一覧']").Should().BeEmpty();
        google.VerifyRendered(Times.Once());
    }

    [Fact]
    public async Task Googleログインの結果で記録画面を表示してログイン欄がログアウトボタンに変わります()
    {
        var 認証欄の位置 = Tested.Find("main").Children.ToList().FindIndex(it => it.LocalName == "div");
        認証欄の位置.Should().BeGreaterThanOrEqualTo(0);

        await ログインする();

        Tested.FindAll(".recorder-panel").Should().ContainSingle();
        var ログアウトボタン = Tested.Find("main").Children[認証欄の位置].QuerySelector("button");
        ログアウトボタン.Should().NotBeNull();
        ログアウトボタン.TextContent.Should().Be("ログアウト");
    }

    [Fact]
    public async Task ログアウトすると記録画面を閉じてGoogleのログインボタンを再描画します()
    {
        await ログインする();

        ログアウトする();

        Tested.FindAll(".recorder-panel").Should().BeEmpty();
        Tested.FindAll("ul[aria-label='作業記録一覧']").Should().BeEmpty();
        google.VerifyRendered(Times.Exactly(2));
    }

    [Fact]
    public async Task ログアウトして再ログインするとプロジェクト追加の下書きが空になります()
    {
        await ログインする();
        追加ダイアログを開く("プロジェクトA");

        ログアウトする();
        await ログインする();
        Tested.Find(".project-add-button").Click();

        Tested.Find("[role=dialog] input").GetAttribute("value").Should().BeEmpty();
    }

    [Fact]
    public async Task ログアウトして再ログインすると前のセッションのプロジェクトタブが残らず未指定だけになります()
    {
        await ログインする();
        プロジェクトを登録する("プロジェクトA");
        プロジェクトを選ぶ("プロジェクトA");

        ログアウトする();
        await ログインする();

        Tested.FindAll("[role=tab]").Should().ContainSingle().Which.TextContent.Should().Be("未指定");
    }

    [Fact]
    public async Task 再ログイン後の一覧が空なら前の記録行が消えて記録欄に開始ボタンを表示します()
    {
        再ログインすると空の一覧を返す();
        await ログインする();
        Tested.FindAll("ul[aria-label='作業記録一覧'] li").Should().ContainSingle();
        Tested.Find(".recorder-panel .record-button").TextContent.Should().Be("記録を終了");

        ログアウトする();
        await ログインする();

        Tested.FindAll("ul[aria-label='作業記録一覧'] li").Should().BeEmpty();
        Tested.Find(".recorder-panel .record-button").TextContent.Should().Be("記録を開始");
    }

    [Fact]
    public async Task ログアウト前の初回一覧が再ログイン後に届いても新しい一覧を変更しません()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<TimeRecord>>();
        一覧取得の応答を保留する(応答.Task);
        再ログインすると空の一覧を返す(記録サービス.Object);
        await ログインする();
        一覧取得の回数を確認する(記録サービス, Times.Once());

        ログアウトする();
        await ログインする();
        応答.SetResult([未終了の記録]);
        await Tested.InvokeAsync(() => 応答.Task);

        Tested.FindAll("ul[aria-label='作業記録一覧'] li").Should().BeEmpty();
        Tested.Find(".recorder-panel .record-button").TextContent.Should().Be("記録を開始");
    }

    [Fact]
    public async Task ログアウト前の開始応答が再ログイン後に届いても新しい一覧を変更しません()
    {
        var 応答 = new TaskCompletionSource<TimeRecord>();
        開始の応答を保留する(応答.Task);
        再ログインすると空の一覧を返す(記録サービス.Object);
        await ログインする();
        var 開始 = Tested.Find(".recorder-panel .record-button").ClickAsync(new());
        開始の要求回数を確認する(Times.Once());

        ログアウトする();
        await ログインする();
        応答.SetResult(未終了の記録);
        await 開始;

        Tested.FindAll("ul[aria-label='作業記録一覧'] li").Should().BeEmpty();
        Tested.Find(".recorder-panel .record-button").TextContent.Should().Be("記録を開始");
    }

    [Fact]
    public void 画面の見出しにアプリ名を表示します()
    {
        Tested.Find("h1").TextContent.Should().Be("Kizamu");
    }

    [Fact]
    public void 画面のフッターにサーバー接続状態のコンポーネントを配置します()
    {
        context.ComponentFactories.AddStub<HealthStatusView>("<p data-testid='health-status'></p>");

        Tested.FindAll("footer [data-testid='health-status']").Should().ContainSingle();
    }

    [Fact]
    public async Task 追加ボタンを押すとプロジェクト追加ポップアップを表示します()
    {
        await ログインする();

        Tested.Find(".project-add-button").Click();

        Tested.FindAll("[role=dialog]").Should().ContainSingle();
    }

    [Fact]
    public async Task プロジェクトの追加をキャンセルするとポップアップを閉じます()
    {
        await ログインする();
        追加ダイアログを開く("プロジェクトA");

        Tested.FindAll("[role=dialog] button").Single(it => it.TextContent == "キャンセル").Click();

        Tested.FindAll("[role=dialog]").Should().BeEmpty();
    }

    [Fact]
    public async Task 入力したプロジェクト名で登録するとその名前のタブが表示されます()
    {
        await ログインする();
        追加ダイアログを開く("プロジェクトA");

        Tested.FindAll("[role=dialog] button").Single(it => it.TextContent == "登録").Click();

        var タブの表示名 =
            from tab in Tested.FindAll("[role=tab]")
            select tab.TextContent;
        タブの表示名.Should().Contain("プロジェクトA");
    }

    [Fact]
    public async Task 名前付きプロジェクトでは未指定の記録を表示せず未指定に戻ると再取得せず同じ記録を表示します()
    {
        一覧の応答を設定する(記録サービス, [未終了の記録]);
        await ログインする();
        プロジェクトを登録する("プロジェクトA");

        プロジェクトを選ぶ("プロジェクトA");

        Tested.FindAll("[role=tablist] [aria-selected=true]").Should().ContainSingle().Which.TextContent.Should().Be("プロジェクトA");
        Tested.FindAll(".recorder-panel").Should().BeEmpty();
        Tested.FindAll("ul[aria-label='作業記録一覧']").Should().BeEmpty();

        プロジェクトを選ぶ("未指定");

        Tested.FindAll("[role=tablist] [aria-selected=true]").Should().ContainSingle().Which.TextContent.Should().Be("未指定");
        Tested.FindAll("ul[aria-label='作業記録一覧'] li").Should().ContainSingle();
        Tested.Find(".recorder-panel .record-button").TextContent.Should().Be("記録を終了");
        一覧取得の回数を確認する(記録サービス, Times.Once());
    }

    Task ログインする() => Tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));

    void ログアウトする() => Tested.FindAll("button").Single(it => it.TextContent == "ログアウト").Click();

    void プロジェクトを登録する(string name)
    {
        追加ダイアログを開く(name);
        Tested.FindAll("[role=dialog] button").Single(it => it.TextContent == "登録").Click();
    }

    void 追加ダイアログを開く(string name)
    {
        Tested.Find(".project-add-button").Click();
        Tested.Find("[role=dialog] input").Change(name);
    }

    void プロジェクトを選ぶ(string name) => Tested.FindAll("[role=tab]").Single(it => it.TextContent == name).Click();

    void 記録サービスの生成を設定する(Func<string, ITimeRecordGateway> create) =>
        context.Services.AddSingleton(create);

    void 再ログインすると空の一覧を返す(ITimeRecordGateway? initial = null)
    {
        var ログインごとの記録サービス =
            new Queue<ITimeRecordGateway>(
                [
                    initial ?? 一覧を返す記録サービスを用意する([未終了の記録]).Object,
                    一覧を返す記録サービスを用意する([]).Object,
                ]);
        記録サービスの生成を設定する(_ => ログインごとの記録サービス.Dequeue());
    }

    void 一覧取得の応答を保留する(Task<ImmutableArray<TimeRecord>> response) =>
        記録サービス.Setup(it => it.GetTimeRecordsAsync()).Returns(response);

    void 開始の応答を保留する(Task<TimeRecord> response) =>
        記録サービス.Setup(it => it.StartTimeRecordAsync()).Returns(response);

    void 開始の要求回数を確認する(Times times) =>
        記録サービス.Verify(it => it.StartTimeRecordAsync(), times);

    public void Dispose() => context.Dispose();
}
