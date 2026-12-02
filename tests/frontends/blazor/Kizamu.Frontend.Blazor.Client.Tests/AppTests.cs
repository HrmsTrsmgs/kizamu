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

/// <summary>ログイン中のセッションと、認証欄・タブ・登録ダイアログ・記録画面の間で受け渡す状態と操作を検証します。</summary>
public sealed class AppTests : IDisposable
{
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();

    /// <summary>ケース中の操作と検証に使い回す、初回アクセス時に描画した画面です。</summary>
    IRenderedComponent<Client.App> Tested => field ??= context.Render<Client.App>();

    /// <summary>親画面が認証部品へ渡した状態とコールバックを読み取ります。</summary>
    CapturedParameterView<AuthenticationControls> 認証欄 =>
        Tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;

    /// <summary>親画面からタブへ渡った一覧・選択状態・操作を取得します。</summary>
    CapturedParameterView<ProjectTabs> プロジェクトタブ =>
        Tested.FindComponent<Stub<ProjectTabs>>().Instance.Parameters;

    /// <summary>ダイアログへ渡った下書き、失敗状態、登録・キャンセル操作を取得します。</summary>
    CapturedParameterView<ProjectRegistrationDialog> 登録ダイアログ =>
        Tested.FindComponent<Stub<ProjectRegistrationDialog>>().Instance.Parameters;

    /// <summary>親が現在のセッションの記録画面へ渡したパラメーターを取得します。</summary>
    CapturedParameterView<TimeRecorderView> 記録画面 =>
        Tested.FindComponent<Stub<TimeRecorderView>>().Instance.Parameters;

    /// <summary>子コンポーネントをスタブに置き換え、ログイン時に空の一覧を取得できるサービスを登録します。</summary>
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

    /// <summary>未ログイン時は認証欄へ未認証を渡し記録画面を配置しません。</summary>
    [Fact]
    public void 未ログイン時は認証欄へ未認証を渡し記録画面を配置しません()
    {
        認証欄.Get(it => it.IsSignedIn).Should().BeFalse();
        Tested.FindComponents<Stub<TimeRecorderView>>().Should().BeEmpty();
    }

    /// <summary>ログインすると記録画面を配置し認証欄へ認証済みを渡します。</summary>
    [Fact]
    public async Task ログインすると記録画面を配置し認証欄へ認証済みを渡します()
    {
        await ログインする();

        Tested.FindComponents<Stub<TimeRecorderView>>().Should().ContainSingle();
        認証欄.Get(it => it.IsSignedIn).Should().BeTrue();
    }

    /// <summary>初回ログインと再ログインの両方で、そのとき受け取った ID トークンを記録サービスの生成元へ渡すことを確かめます。</summary>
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

    /// <summary>認証済みの間に届いた認証通知では記録画面のセッションを作り直しません。</summary>
    [Fact]
    public async Task 認証済みの間に届いた認証通知では記録画面のセッションを作り直しません()
    {
        await ログインする();
        var 最初のViewModel = 記録画面.Get(it => it.ViewModel);

        await ログインする("second-notification");

        記録画面.Get(it => it.ViewModel).Should().BeSameAs(最初のViewModel);
    }

    /// <summary>ログアウトすると記録画面を外して認証欄へ未認証を渡します。</summary>
    [Fact]
    public async Task ログアウトすると記録画面を外して認証欄へ未認証を渡します()
    {
        await ログインする();

        await ログアウトする();

        Tested.FindComponents<Stub<TimeRecorderView>>().Should().BeEmpty();
        認証欄.Get(it => it.IsSignedIn).Should().BeFalse();
    }

    /// <summary>再ログインすると新しい記録画面のViewModelを渡します。</summary>
    [Fact]
    public async Task 再ログインすると新しい記録画面のViewModelを渡します()
    {
        await ログインする();
        var 前のViewModel = 記録画面.Get(it => it.ViewModel);

        await ログアウトする();
        await ログインする();

        記録画面.Get(it => it.ViewModel).Should().NotBeSameAs(前のViewModel);
    }

    /// <summary>名前を入力した後にログアウトし、再ログインして開いたダイアログの入力欄が空であることを確かめます。</summary>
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

    /// <summary>再ログイン後のタブには以前のプロジェクト一覧と選択を引き継ぎません。</summary>
    [Fact]
    public async Task 再ログイン後のタブには以前のプロジェクト一覧と選択を引き継ぎません()
    {
        await ログインする();
        await 追加ダイアログを開く();
        await プロジェクト名を入力する("プロジェクトA");
        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());
        await プロジェクトを選ぶ(プロジェクトタブ.Get(it => it.ViewModel).Tabs[1]);

        await ログアウトする();
        await ログインする();

        プロジェクトタブ.Get(it => it.ViewModel).Tabs.Should().ContainSingle().Which.Should().BeNull();
        プロジェクトタブ.Get(it => it.ViewModel).SelectedProject.Should().BeNull();
    }

    /// <summary>画面を表示すると、主見出しにアプリ名「Kizamu」が表示されることを確かめます。</summary>
    [Fact]
    public void 画面の見出しにアプリ名を表示します()
    {
        Tested.Find("h1").TextContent.Should().Be("Kizamu");
    }

    /// <summary>画面のフッターにサーバー接続状態のコンポーネントを配置します。</summary>
    [Fact]
    public void 画面のフッターにサーバー接続状態のコンポーネントを配置します()
    {
        Tested.FindAll("footer [data-testid='health-status']").Should().ContainSingle();
    }

    /// <summary>ログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します。</summary>
    [Fact]
    public async Task ログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します()
    {
        const string 認証結果 = "account-token";
        認証結果に対応する一覧を用意する(認証結果, [new("開発")]);

        await ログインする(認証結果);

        Tested.WaitForAssertion(() => プロジェクトタブ.Get(it => it.ViewModel).Tabs.Select(it => it?.Name).Should().Equal(null, "開発"));
    }

    /// <summary>プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します。</summary>
    [Fact]
    public async Task プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します()
    {
        プロジェクト一覧を失敗させる(new HttpRequestException());

        await ログインする();

        Tested.WaitForAssertion(() =>
            Tested.Find("[role=alert]").TextContent.Should().Contain("プロジェクト一覧").And.Contain("確認できません"));
    }

    /// <summary>プロジェクト一覧の取得で認証を確認できないと再ログインを案内します。</summary>
    [Fact]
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

    /// <summary>ログアウトした利用者の遅い一覧応答は再ログイン後のタブに混ざりません。</summary>
    [Fact]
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

        Tested.WaitForAssertion(() => プロジェクトタブ.Get(it => it.ViewModel).Tabs.Select(it => it?.Name).Should().Equal(null, "今の一覧"));
    }

    /// <summary>プロジェクト追加の操作を受けるとダイアログを配置します。</summary>
    [Fact]
    public async Task プロジェクト追加の操作を受けるとダイアログを配置します()
    {
        await ログインする();

        await 追加ダイアログを開く();

        Tested.FindComponents<Stub<ProjectRegistrationDialog>>().Should().ContainSingle();
    }

    /// <summary>キャンセルの操作を受けるとダイアログを外します。</summary>
    [Fact]
    public async Task キャンセルの操作を受けるとダイアログを外します()
    {
        await ログインする();
        await 追加ダイアログを開く();

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnCancel).InvokeAsync());

        Tested.FindComponents<Stub<ProjectRegistrationDialog>>().Should().BeEmpty();
    }

    /// <summary>登録時に認証を確認できないと再ログインを案内します。</summary>
    [Fact]
    public async Task 登録時に認証を確認できないと再ログインを案内します()
    {
        await 登録に失敗する追加ダイアログを開く(new AuthenticationRequiredException());

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        Tested.Find("[role=alert]").TextContent.Should().Be("認証を確認できませんでした。もう一度Googleでログインしてください。");
    }

    /// <summary>登録要求が失敗すると、表示中のダイアログに登録失敗を示す状態が渡ることを確かめます。</summary>
    [Fact]
    public async Task 登録失敗状態をダイアログへ渡します()
    {
        await 登録に失敗する追加ダイアログを開く(new InvalidOperationException());

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        登録ダイアログ.Get(it => it.IsRegistrationFailed).Should().BeTrue();
    }

    /// <summary>ダイアログから登録すると入力した名前のプロジェクトをタブへ渡します。</summary>
    [Fact]
    public async Task ダイアログから登録すると入力した名前のプロジェクトをタブへ渡します()
    {
        await ログインする();
        await 追加ダイアログを開く();
        await プロジェクト名を入力する("プロジェクトA");

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        プロジェクトタブ.Get(it => it.ViewModel).Tabs.Select(it => it?.Name).Should().Equal(null, "プロジェクトA");
    }

    /// <summary>タブで選んだプロジェクトをタブと記録画面の両方へ渡します。</summary>
    [Fact]
    public async Task タブで選んだプロジェクトをタブと記録画面の両方へ渡します()
    {
        await ログインする();
        var 選ぶプロジェクト = new Project("プロジェクトA");

        await プロジェクトを選ぶ(選ぶプロジェクト);

        プロジェクトタブ.Get(it => it.ViewModel).SelectedProject.Should().BeSameAs(選ぶプロジェクト);
        記録画面.Get(it => it.SelectedProject).Should().BeSameAs(選ぶプロジェクト);
    }

    /// <summary>指定のトークンを認証結果として画面に通知し、ログイン処理の完了を待ちます。</summary>
    Task ログインする(string token = "google-id-token") =>
        Tested.InvokeAsync(() => 認証欄.Get(it => it.OnCredential).InvokeAsync(token));

    /// <summary>認証部品に渡されたログアウト通知を呼び、セッション終了後の画面にします。</summary>
    Task ログアウトする() =>
        Tested.InvokeAsync(() => 認証欄.Get(it => it.OnSignOut).InvokeAsync());

    /// <summary>タブの追加操作を通して登録フォームを表示します。</summary>
    Task 追加ダイアログを開く() =>
        Tested.InvokeAsync(() => プロジェクトタブ.Get(it => it.OnAddProject).InvokeAsync());

    /// <summary>指定した例外で登録が失敗するサービスを使うフォームを用意します。</summary>
    async Task 登録に失敗する追加ダイアログを開く(Exception error)
    {
        var gateway = 一覧の応答を返す(Task.FromResult(ImmutableArray<Project>.Empty));
        Mock.Get(gateway).Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ThrowsAsync(error);
        プロジェクトサービスの生成を設定する(_ => gateway);
        await ログインする();
        await 追加ダイアログを開く();
    }

    /// <summary>ダイアログから親への変更通知に名前を渡し、下書きを更新します。</summary>
    Task プロジェクト名を入力する(string name) =>
        Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.ProjectNameChanged).InvokeAsync(name));

    /// <summary>タブから選択通知を送り、親画面の選択先を変更します。</summary>
    Task プロジェクトを選ぶ(Project? project) =>
        Tested.InvokeAsync(() => プロジェクトタブ.Get(it => it.OnSelectProject).InvokeAsync(project));

    /// <summary>認証結果ごとにどの記録サービスを使うかをテスト側で指定します。</summary>
    void 記録サービスの生成を設定する(Func<string, ITimeRecordGateway> create) =>
        context.Services.AddSingleton(create);

    /// <summary>ログイン時に生成されるプロジェクトサービスをテスト用に差し替えます。</summary>
    void プロジェクトサービスの生成を設定する(Func<string, IProjectGateway> create) =>
        context.Services.AddSingleton(create);

    /// <summary>指定した認証結果でログインしたときに返すプロジェクト一覧を設定します。</summary>
    void 認証結果に対応する一覧を用意する(string token, ImmutableArray<Project> projects) =>
        認証結果でプロジェクトサービスを切り替える(
            token, () => 一覧の応答を返す(Task.FromResult(projects)), ProjectGatewayMocks.Create);

    /// <summary>以前のログインの一覧応答を後から完了できるようにし、次のログインには別の一覧を返します。</summary>
    (IProjectGateway Gateway, Action<ImmutableArray<Project>> Respond) 認証結果に対応する一覧の応答を保留する(
        string token, ImmutableArray<Project> nextProjects)
    {
        var response = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = 一覧の応答を返す(response.Task);
        認証結果でプロジェクトサービスを切り替える(
            token, () => gateway, () => 一覧の応答を返す(Task.FromResult(nextProjects)));
        return (gateway, response.SetResult);
    }

    /// <summary>トークンの一致・不一致で別のサービスを生成し、異なるログインの応答を分離します。</summary>
    void 認証結果でプロジェクトサービスを切り替える(
        string token, Func<IProjectGateway> matchingGateway, Func<IProjectGateway> otherGateway) =>
        プロジェクトサービスの生成を設定する(it => it == token ? matchingGateway() : otherGateway());

    /// <summary>ログイン後の一覧取得が指定の例外で失敗する応答を用意します。</summary>
    void プロジェクト一覧を失敗させる(Exception error) =>
        プロジェクトサービスの生成を設定する(_ => 一覧の応答を返す(Task.FromException<ImmutableArray<Project>>(error)));

    /// <summary>指定の非同期応答を一覧の要求に返すプロジェクトサービスを作ります。</summary>
    static IProjectGateway 一覧の応答を返す(Task<ImmutableArray<Project>> response)
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.GetProjectsAsync()).Returns(response);
        return gateway.Object;
    }

    /// <summary>応答待ちやログイン切り替えをまたいで、一覧取得の回数が期待どおりかを確認します。</summary>
    static void 一覧要求の回数を確認する(IProjectGateway gateway, Times times) =>
        Mock.Get(gateway).Verify(it => it.GetProjectsAsync(), times);

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
