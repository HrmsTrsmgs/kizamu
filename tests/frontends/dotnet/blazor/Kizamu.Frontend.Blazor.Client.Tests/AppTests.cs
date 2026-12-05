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
        Arrange記録サービスの生成(_ => 一覧を返す記録サービスを用意する([]).Object);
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

    /// <summary>ログアウトすると記録画面を外して認証欄へ未認証を渡します。</summary>
    [Fact]
    public async Task ログアウトすると記録画面を外して認証欄へ未認証を渡します()
    {
        await ログインする();

        await ログアウトする();

        Tested.FindComponents<Stub<TimeRecorderView>>().Should().BeEmpty();
        認証欄.Get(it => it.IsSignedIn).Should().BeFalse();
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
        ArrangeForログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します(認証結果, [new("開発")]);

        await ログインする(認証結果);

        Tested.WaitForAssertion(() => プロジェクトタブ.Get(it => it.ViewModel).Tabs.Select(it => it?.Name).Should().Equal(null, "開発"));
    }

    /// <summary>指定した認証結果でログインしたときに返すプロジェクト一覧を設定します。</summary>
    void ArrangeForログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します(string token, ImmutableArray<Project> projects) =>
        Arrange認証結果ごとのプロジェクトサービス(
            token, () => ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(projects)), ProjectGatewayMocks.Create);

    /// <summary>プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します。</summary>
    [Fact]
    public async Task プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します()
    {
        Arrangeプロジェクト一覧の失敗(new ProjectListUnavailableException(new HttpRequestException()));

        await ログインする();

        Tested.WaitForAssertion(
            () => Tested.Find("[role=alert]").TextContent.Should().Contain("プロジェクト一覧").And.Contain("確認できません"));
    }

    /// <summary>プロジェクト一覧の取得で認証を確認できないと再ログインを案内します。</summary>
    [Fact]
    public async Task プロジェクト一覧の取得で認証を確認できないと再ログインを案内します()
    {
        Arrangeプロジェクト一覧の失敗(new AuthenticationRequiredException());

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
        var (前のサービス, 前の応答を返す) = ArrangeForログアウトした利用者の遅い一覧応答は再ログイン後のタブに混ざりません(前の認証結果, [new("今の一覧")]);
        var 前のログイン = ログインする(前の認証結果);
        try
        {
            Tested.WaitForAssertion(() => 前のサービス.ShouldHaveReceivedListRequest(Times.Once()));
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

    /// <summary>以前のログインの一覧応答を後から完了できるようにし、次のログインには別の一覧を返します。</summary>
    (IProjectGateway Gateway, Action<ImmutableArray<Project>> Respond) ArrangeForログアウトした利用者の遅い一覧応答は再ログイン後のタブに混ざりません(
        string token, ImmutableArray<Project> nextProjects)
    {
        var response = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = ProjectGatewayMocks.CreateWithListResponse(response.Task);
        Arrange認証結果ごとのプロジェクトサービス(
            token, () => gateway, () => ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(nextProjects)));
        return (gateway, response.SetResult);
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
        await Arrange追加ダイアログ();

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnCancel).InvokeAsync());

        Tested.FindComponents<Stub<ProjectRegistrationDialog>>().Should().BeEmpty();
    }

    /// <summary>登録時に認証を確認できないと再ログインを案内します。</summary>
    [Fact]
    public async Task 登録時に認証を確認できないと再ログインを案内します()
    {
        await Arrange登録に失敗する追加ダイアログ(new AuthenticationRequiredException());

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        Tested.Find("[role=alert]").TextContent.Should().Be("認証を確認できませんでした。もう一度Googleでログインしてください。");
    }

    /// <summary>登録要求が失敗すると、表示中のダイアログに登録失敗を示す状態が渡ることを確かめます。</summary>
    [Fact]
    public async Task 登録失敗状態をダイアログへ渡します()
    {
        await Arrange登録に失敗する追加ダイアログ(new InvalidOperationException());

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        登録ダイアログ.Get(it => it.IsRegistrationFailed).Should().BeTrue();
    }

    /// <summary>ダイアログから登録すると入力した名前のプロジェクトをタブへ渡します。</summary>
    [Fact]
    public async Task ダイアログから登録すると入力した名前のプロジェクトをタブへ渡します()
    {
        await ArrangeForダイアログから登録すると入力した名前のプロジェクトをタブへ渡します("プロジェクトA");

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        プロジェクトタブ.Get(it => it.ViewModel).Tabs.Select(it => it?.Name).Should().Equal(null, "プロジェクトA");
    }

    /// <summary>開いた登録ダイアログに指定したプロジェクト名を入力しておきます。</summary>
    async Task ArrangeForダイアログから登録すると入力した名前のプロジェクトをタブへ渡します(string projectName)
    {
        await Arrange追加ダイアログ();
        await プロジェクト名を入力する(projectName);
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

    /// <summary>ダイアログから親への変更通知に名前を渡し、下書きを更新します。</summary>
    Task プロジェクト名を入力する(string name) =>
        Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.ProjectNameChanged).InvokeAsync(name));

    /// <summary>タブから選択通知を送り、親画面の選択先を変更します。</summary>
    Task プロジェクトを選ぶ(Project? project) =>
        Tested.InvokeAsync(() => プロジェクトタブ.Get(it => it.OnSelectProject).InvokeAsync(project));

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定した例外で登録が失敗するサービスを使うフォームを用意します。</summary>
    async Task Arrange登録に失敗する追加ダイアログ(Exception error)
    {
        var gateway = ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(ImmutableArray<Project>.Empty));
        gateway.FailRegistration(error);
        Arrangeプロジェクトサービスの生成(_ => gateway);
        await Arrange追加ダイアログ();
    }

    /// <summary>既定の利用者がログインして追加ダイアログを開いた状態を用意します。</summary>
    async Task Arrange追加ダイアログ()
    {
        await ログインする();
        await 追加ダイアログを開く();
    }

    /// <summary>認証結果ごとにどの記録サービスを使うかをテスト側で指定します。</summary>
    void Arrange記録サービスの生成(Func<string, ITimeRecordGateway> create) =>
        context.Services.AddSingleton(create);

    /// <summary>ログイン時に生成されるプロジェクトサービスをテスト用に差し替えます。</summary>
    void Arrangeプロジェクトサービスの生成(Func<string, IProjectGateway> create) =>
        context.Services.AddSingleton(create);

    /// <summary>トークンの一致・不一致で別のサービスを生成し、異なるログインの応答を分離します。</summary>
    void Arrange認証結果ごとのプロジェクトサービス(
        string token, Func<IProjectGateway> matchingGateway, Func<IProjectGateway> otherGateway) =>
        Arrangeプロジェクトサービスの生成(it => it == token ? matchingGateway() : otherGateway());

    /// <summary>ログイン後の一覧取得が指定の例外で失敗する応答を用意します。</summary>
    void Arrangeプロジェクト一覧の失敗(Exception error) =>
        Arrangeプロジェクトサービスの生成(_ => ProjectGatewayMocks.CreateWithListResponse(Task.FromException<ImmutableArray<Project>>(error)));
}
