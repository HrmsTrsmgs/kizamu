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

    /// <summary>ログイン時に取得する通常のプロジェクトです。</summary>
    readonly Project 開発 = new("開発");

    /// <summary>タブから選択する通常のプロジェクトです。</summary>
    readonly Project 選ぶプロジェクト = new("プロジェクトA");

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
        Arrangeプロジェクトサービスの生成(_ => ProjectGatewayMocks.Create());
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
        ArrangeForログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します(認証結果, [開発]);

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

    /// <summary>登録成功後は開いたダイアログを閉じ終えてから取り除きます。</summary>
    [Fact]
    public async Task 登録成功後は開いたダイアログを閉じ終えてから取り除きます()
    {
        var (module, 閉じる処理, 開いたダイアログ) = await ArrangeFor登録成功後は開いたダイアログを閉じ終えてから取り除きます();

        var 登録 = Tested.Find(".project-register-button").ClickAsync(new());

        var 呼び出し = module.VerifyInvoke("closeModal");
        呼び出し.Arguments.Should().ContainSingle().Which.Should().Be(開いたダイアログ);
        Tested.FindAll("dialog").Should().ContainSingle();
        閉じる処理.SetVoidResult();
        await 登録;
        Tested.WaitForAssertion(() => Tested.FindAll("dialog").Should().BeEmpty());
    }

    /// <summary>実際の登録ダイアログを開き、有効なプロジェクト名を入力します。</summary>
    async Task<(BunitJSModuleInterop Module, JSRuntimeInvocationHandler Close, object? OpenedElement)>
        ArrangeFor登録成功後は開いたダイアログを閉じ終えてから取り除きます()
    {
        var dialog = await Arrange実際のダイアログを開きます();
        Tested.Find("dialog input").Change("プロジェクトA");
        return dialog;
    }

    /// <summary>キャンセル後は標準モーダルを閉じ終えてからdialog要素を外します。</summary>
    [Fact(Skip = "F04-02 キャンセル時の既存の終了順を実画面との接続でも確認するケースです。実ダイアログで close 完了までの DOM 保持と完了後の除去を検証するとき解除します。")]
    public async Task キャンセル後は標準モーダルを閉じ終えてからdialog要素を外します()
    {
        var (module, 閉じる処理, 開いたダイアログ) = await Arrange実際のダイアログを開きます();

        var キャンセル = Tested.Find(".project-cancel-button").ClickAsync(new());

        var 呼び出し = module.VerifyInvoke("closeModal");
        呼び出し.Arguments.Should().ContainSingle().Which.Should().Be(開いたダイアログ);
        Tested.FindAll("dialog").Should().ContainSingle();
        閉じる処理.SetVoidResult();
        await キャンセル;
        Tested.FindAll("dialog").Should().BeEmpty();
    }

    /// <summary>登録通信中にキャンセルした後、遅れて成功してもダイアログを再表示しません。</summary>
    [Fact(Skip = "F04-07 既存のキャンセル契約を別サイクルで検証します。登録中のキャンセル完了後に成功応答が届くケースに着手するとき解除します。")]
    public async Task 登録通信中にキャンセルした後に成功応答が届いてもダイアログを再表示しません()
    {
        var 応答 = new TaskCompletionSource<Project>(TaskCreationOptions.RunContinuationsAsynchronously);
        var (gateway, 閉じる処理) = await ArrangeFor登録通信中にキャンセルした後に成功応答が届いてもダイアログを再表示しません(応答.Task);

        var 登録 = Tested.Find(".project-register-button").ClickAsync(new());
        gateway.ShouldHaveReceivedRegistrationRequest("プロジェクトA", Times.Once());
        var キャンセル = Tested.Find(".project-cancel-button").ClickAsync(new());
        閉じる処理.SetVoidResult();
        await キャンセル;
        Tested.FindAll("dialog").Should().BeEmpty();

        応答.SetResult(new Project("プロジェクトA"));
        await 登録;

        Tested.FindAll("dialog").Should().BeEmpty();
    }

    /// <summary>登録応答を保留し、実際のダイアログにプロジェクト名を入力します。</summary>
    async Task<(IProjectGateway Gateway, JSRuntimeInvocationHandler Close)>
        ArrangeFor登録通信中にキャンセルした後に成功応答が届いてもダイアログを再表示しません(Task<Project> response)
    {
        var gateway = ProjectGatewayMocks.Create();
        gateway.RespondWithRegistration(response);
        Arrangeプロジェクトサービスの生成(_ => gateway);
        var (_, close, _) = await Arrange実際のダイアログを開きます();
        Tested.Find("dialog input").Change("プロジェクトA");
        return (gateway, close);
    }

    /// <summary>タブで選んだプロジェクトをタブと記録画面の両方へ渡します。</summary>
    [Fact]
    public async Task タブで選んだプロジェクトをタブと記録画面の両方へ渡します()
    {
        await ログインする();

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

    /// <summary>実際の登録ダイアログを開き、閉じる処理を後から完了できるようにします。</summary>
    async Task<(BunitJSModuleInterop Module, JSRuntimeInvocationHandler Close, object? OpenedElement)>
        Arrange実際のダイアログを開きます()
    {
        var dialogFactory = context.ComponentFactories.Single(it => it.CanCreate(typeof(ProjectRegistrationDialog)));
        context.ComponentFactories.Remove(dialogFactory);
        var module = context.JSInterop.SetupModule("./project-registration-dialog.js");
        module.SetupVoid("showModal", _ => true).SetVoidResult();
        var close = module.SetupVoid("closeModal", _ => true);
        await Arrange追加ダイアログ();

        var openedElement = module.VerifyInvoke("showModal").Arguments.Should().ContainSingle().Which;
        openedElement.ShouldBeElementReferenceTo(Tested.Find("dialog"));
        return (module, close, openedElement);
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
