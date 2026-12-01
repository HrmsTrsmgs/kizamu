using System.Collections.Immutable;
using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Authentication;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Client.Projects;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

using static TimeRecords.TimeRecordGatewayMocks;

public sealed class AppTests : IDisposable
{
    readonly BunitContext context = new();

    IRenderedComponent<Client.App> Tested => field ??= context.Render<Client.App>();

    CapturedParameterView<AuthenticationControls> 認証欄 =>
        Tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;

    CapturedParameterView<ProjectTabs> プロジェクトタブ =>
        Tested.FindComponent<Stub<ProjectTabs>>().Instance.Parameters;

    CapturedParameterView<ProjectRegistrationDialog> 登録ダイアログ =>
        Tested.FindComponent<Stub<ProjectRegistrationDialog>>().Instance.Parameters;

    CapturedParameterView<TimeRecorderView> 記録画面 =>
        Tested.FindComponent<Stub<TimeRecorderView>>().Instance.Parameters;

    public AppTests()
    {
        context.ComponentFactories.AddStub<AuthenticationControls>();
        context.ComponentFactories.AddStub<ProjectTabs>();
        context.ComponentFactories.AddStub<ProjectRegistrationDialog>();
        context.ComponentFactories.AddStub<TimeRecorderView>();
        context.ComponentFactories.AddStub<HealthStatusView>("<p data-testid='health-status'></p>");
        記録サービスの生成を設定する(_ => 一覧を返す記録サービスを用意する([]).Object);
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => ProjectGatewayMocks.Create());
    }

    [Fact]
    public void 未ログイン時は認証欄へ未認証を渡し記録画面を配置しません()
    {
        認証欄.Get(it => it.IsSignedIn).Should().BeFalse();
        Tested.FindComponents<Stub<TimeRecorderView>>().Should().BeEmpty();
    }

    [Fact]
    public async Task ログインすると記録画面を配置し認証欄へ認証済みを渡します()
    {
        await ログインする();

        Tested.FindComponents<Stub<TimeRecorderView>>().Should().ContainSingle();
        認証欄.Get(it => it.IsSignedIn).Should().BeTrue();
    }

    [Fact]
    public async Task 認証欄から受け取ったIDトークンを記録サービスの生成へ渡します()
    {
        List<string> 受け取ったトークン = [];
        記録サービスの生成を設定する(token =>
        {
            受け取ったトークン.Add(token);
            return 一覧を返す記録サービスを用意する([]).Object;
        });

        await ログインする("first-id-token");
        await ログアウトする();
        await ログインする("next-id-token");

        受け取ったトークン.Should().Equal("first-id-token", "next-id-token");
    }

    [Fact]
    public async Task 認証済みの間に届いた認証通知では記録画面のセッションを作り直しません()
    {
        await ログインする();
        var 最初のViewModel = 記録画面.Get(it => it.ViewModel);

        await ログインする("second-notification");

        記録画面.Get(it => it.ViewModel).Should().BeSameAs(最初のViewModel);
    }

    [Fact]
    public async Task ログアウトすると記録画面を外して認証欄へ未認証を渡します()
    {
        await ログインする();

        await ログアウトする();

        Tested.FindComponents<Stub<TimeRecorderView>>().Should().BeEmpty();
        認証欄.Get(it => it.IsSignedIn).Should().BeFalse();
    }

    [Fact]
    public async Task 再ログインすると新しい記録画面のViewModelを渡します()
    {
        await ログインする();
        var 前のViewModel = 記録画面.Get(it => it.ViewModel);

        await ログアウトする();
        await ログインする();

        記録画面.Get(it => it.ViewModel).Should().NotBeSameAs(前のViewModel);
    }

    [Fact]
    public async Task 再ログインして開いた登録ダイアログには以前の下書きを渡しません()
    {
        await ログインする();
        await 追加ダイアログを開く();
        await プロジェクト名を入力する("プロジェクトA");
        登録ダイアログ.Get(it => it.ProjectName).Should().Be("プロジェクトA");

        await ログアウトする();
        await ログインする();
        await 追加ダイアログを開く();

        登録ダイアログ.Get(it => it.ProjectName).Should().BeEmpty();
    }

    [Fact]
    public async Task 再ログイン後のタブには以前のプロジェクト一覧と選択を引き継ぎません()
    {
        await ログインする();
        await 追加ダイアログを開く();
        await プロジェクト名を入力する("プロジェクトA");
        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());
        await プロジェクトを選ぶ(プロジェクトタブ.Get(it => it.Projects).Single());

        await ログアウトする();
        await ログインする();

        プロジェクトタブ.Get(it => it.Projects).Should().BeEmpty();
        プロジェクトタブ.Get(it => it.SelectedProject).Should().BeNull();
    }

    [Fact]
    public void 画面の見出しにアプリ名を表示します()
    {
        Tested.Find("h1").TextContent.Should().Be("Kizamu");
    }

    [Fact]
    public void 画面のフッターにサーバー接続状態のコンポーネントを配置します()
    {
        Tested.FindAll("footer [data-testid='health-status']").Should().ContainSingle();
    }

    [Fact(Skip = "01-画面-01 ログイン後の取得は未接続。Blazorのタブから取得した一覧を選べるようにするRedで解除します。")]
    public async Task ログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します()
    {
        const string 認証結果 = "account-token";
        認証結果に対応する一覧を用意する(認証結果, [new("開発")]);

        await ログインする(認証結果);

        Tested.WaitForAssertion(() => プロジェクトタブ.Get(it => it.Projects).Should().ContainSingle().Which.Name.Should().Be("開発"));
    }

    [Fact(Skip = "01-画面-03 一覧の失敗通知は未実装。Blazorで一覧を確認できないことを知らせるRedで解除します。")]
    public async Task プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します()
    {
        プロジェクト一覧を失敗させる(new HttpRequestException());

        await ログインする();

        Tested.WaitForAssertion(() => Tested.Find("[role=alert]").TextContent.Should().Contain("プロジェクト").And.Contain("一覧"));
    }

    [Fact(Skip = "01-画面-05 一覧取得時の認証切れは未接続。Blazorで再ログインへ戻すRedで解除します。")]
    public async Task プロジェクト一覧の取得で認証を確認できないと再ログインを案内します()
    {
        プロジェクト一覧を失敗させる(new AuthenticationRequiredException());

        await ログインする();

        Tested.WaitForAssertion(
            () =>
            {
                Tested.Find("[role=alert]").TextContent.Should().Contain("もう一度Googleでログインしてください");
                認証欄.Get(it => it.IsSignedIn).Should().BeFalse();
            });
    }

    [Fact(Skip = "01-画面-07 一覧の初回取得は未接続。Blazorで取得中にログアウトした応答の分離を確認するRedで解除します。")]
    public async Task ログアウトした利用者の遅い一覧応答は再ログイン後のタブに混ざりません()
    {
        const string 前の認証結果 = "previous-token";
        var (前のサービス, 前の応答を返す) = 認証結果に対応する一覧の応答を保留する(前の認証結果, [new("今の一覧")]);
        var 前のログイン = ログインする(前の認証結果);
        try
        {
            Tested.WaitForAssertion(() => 一覧要求の回数を確認する(前のサービス, Times.Once()));
            await ログアウトする();
            await ログインする("next-token");
        }
        finally
        {
            前の応答を返す([new("前の一覧")]);
            await 前のログイン;
        }

        Tested.WaitForAssertion(() => プロジェクトタブ.Get(it => it.Projects).Should().ContainSingle().Which.Name.Should().Be("今の一覧"));
    }

    [Fact]
    public async Task プロジェクト追加の操作を受けるとダイアログを配置します()
    {
        await ログインする();

        await 追加ダイアログを開く();

        Tested.FindComponents<Stub<ProjectRegistrationDialog>>().Should().ContainSingle();
    }

    [Fact]
    public async Task キャンセルの操作を受けるとダイアログを外します()
    {
        await ログインする();
        await 追加ダイアログを開く();

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnCancel).InvokeAsync());

        Tested.FindComponents<Stub<ProjectRegistrationDialog>>().Should().BeEmpty();
    }

    [Fact]
    public async Task 登録時に認証を確認できないと再ログインを案内します()
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ThrowsAsync(new AuthenticationRequiredException());
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => gateway.Object);
        await ログインする();
        await 追加ダイアログを開く();

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        Tested.Find("[role=alert]").TextContent.Should().Be("認証を確認できませんでした。もう一度Googleでログインしてください。");
    }

    [Fact]
    public async Task 登録失敗状態をダイアログへ渡します()
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ThrowsAsync(new InvalidOperationException());
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => gateway.Object);
        await ログインする();
        await 追加ダイアログを開く();

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        登録ダイアログ.Get(it => it.IsRegistrationFailed).Should().BeTrue();
    }

    [Fact]
    public async Task ダイアログから登録すると入力した名前のプロジェクトをタブへ渡します()
    {
        await ログインする();
        await 追加ダイアログを開く();
        await プロジェクト名を入力する("プロジェクトA");

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        プロジェクトタブ.Get(it => it.Projects).Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
    }

    [Fact]
    public async Task タブで選んだプロジェクトをタブと記録画面の両方へ渡します()
    {
        await ログインする();
        var 選ぶプロジェクト = new Project("プロジェクトA");

        await プロジェクトを選ぶ(選ぶプロジェクト);

        プロジェクトタブ.Get(it => it.SelectedProject).Should().BeSameAs(選ぶプロジェクト);
        記録画面.Get(it => it.SelectedProject).Should().BeSameAs(選ぶプロジェクト);
    }

    Task ログインする(string token = "google-id-token") =>
        Tested.InvokeAsync(() => 認証欄.Get(it => it.OnCredential).InvokeAsync(token));

    Task ログアウトする() =>
        Tested.InvokeAsync(() => 認証欄.Get(it => it.OnSignOut).InvokeAsync());

    Task 追加ダイアログを開く() =>
        Tested.InvokeAsync(() => プロジェクトタブ.Get(it => it.OnAddProject).InvokeAsync());

    Task プロジェクト名を入力する(string name) =>
        Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.ProjectNameChanged).InvokeAsync(name));

    Task プロジェクトを選ぶ(Project? project) =>
        Tested.InvokeAsync(() => プロジェクトタブ.Get(it => it.OnSelectProject).InvokeAsync(project));

    void 記録サービスの生成を設定する(Func<string, ITimeRecordGateway> create) =>
        context.Services.AddSingleton(create);

    void プロジェクトサービスの生成を設定する(Func<string, IProjectGateway> create) =>
        context.Services.AddSingleton(create);

    void 認証結果に対応する一覧を用意する(string token, ImmutableArray<Project> projects) =>
        認証結果でプロジェクトサービスを切り替える(
            token, () => 一覧の応答を返す(Task.FromResult(projects)), ProjectGatewayMocks.Create);

    (IProjectGateway Gateway, Action<ImmutableArray<Project>> Respond) 認証結果に対応する一覧の応答を保留する(
        string token, ImmutableArray<Project> nextProjects)
    {
        var response = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = 一覧の応答を返す(response.Task);
        認証結果でプロジェクトサービスを切り替える(
            token, () => gateway, () => 一覧の応答を返す(Task.FromResult(nextProjects)));
        return (gateway, response.SetResult);
    }

    void 認証結果でプロジェクトサービスを切り替える(
        string token, Func<IProjectGateway> matchingGateway, Func<IProjectGateway> otherGateway) =>
        プロジェクトサービスの生成を設定する(it => it == token ? matchingGateway() : otherGateway());

    void プロジェクト一覧を失敗させる(Exception error) =>
        プロジェクトサービスの生成を設定する(_ => 一覧の応答を返す(Task.FromException<ImmutableArray<Project>>(error)));

    static IProjectGateway 一覧の応答を返す(Task<ImmutableArray<Project>> response)
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.GetProjectsAsync()).Returns(response);
        return gateway.Object;
    }

    static void 一覧要求の回数を確認する(IProjectGateway gateway, Times times) =>
        Mock.Get(gateway).Verify(it => it.GetProjectsAsync(), times);

    public void Dispose() => context.Dispose();
}
