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
using Microsoft.Extensions.Configuration;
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

    /// <summary>子部品に渡される状態と操作を観測でき、ログイン時に空の一覧を取得できる画面の前提を用意します。</summary>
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
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task ログインすると記録画面を配置し認証欄へ認証済みを渡します()
    {
        await ログインする();

        Tested.FindComponents<Stub<TimeRecorderView>>().Should().ContainSingle();
        認証欄.Get(it => it.IsSignedIn).Should().BeTrue();
    }

    /// <summary>ログイン後の画面から標準Excelひな型の配信先を選べることを確かめます。</summary>
    [Fact]
    public async Task ログイン後の画面に標準Excelひな型のダウンロードリンクを表示します()
    {
        await Arrangeログイン済みの画面();

        var リンク = Tested.Find("a[download][href='/templates/KizamuData.xlsx']");
        リンク.TextContent.Should().Contain("Excel").And.Contain("ひな型");
    }

    /// <summary>ログアウトすると記録画面を外して認証欄へ未認証を渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task ログアウトすると記録画面を外して認証欄へ未認証を渡します()
    {
        await Arrangeログイン済みの画面();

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

    /// <summary>設定された環境注記を、ログインしていなくても主見出しの後に文字列として表示することを確かめます。</summary>
    [Fact]
    public void 環境注記を設定すると画面の見出し下にテキストとして表示します()
    {
        const string 注記 = "<strong>検証環境</strong>";
        Arrange環境注記を設定する(注記);

        Tested.FindAll("header h1 ~ *").Select(it => it.TextContent).Should().Contain(注記);
    }

    /// <summary>環境注記の設定キーが存在しない場合に空の表示領域を作らないことを確かめます。</summary>
    [Fact]
    public void 環境注記を設定していない場合は注記欄を表示しません()
    {
        context.Services.AddSingleton<IConfiguration>(new ConfigurationManager());

        Tested.FindAll("header h1 ~ p").Should().NotContain(it => string.IsNullOrWhiteSpace(it.TextContent));
    }

    /// <summary>環境注記を空文字で設定した場合に空の表示領域を作らないことを確かめます。</summary>
    [Fact]
    public void 環境注記が空文字の場合は注記欄を表示しません()
    {
        Arrange環境注記を設定する("");

        Tested.FindAll("header h1 ~ p").Should().NotContain(it => string.IsNullOrWhiteSpace(it.TextContent));
    }

    /// <summary>空白だけの環境注記に対して空の表示領域を作らないことを確かめます。</summary>
    [Fact]
    public void 環境注記が空白だけの場合は注記欄を表示しません()
    {
        Arrange環境注記を設定する(" \t\r\n");

        Tested.FindAll("header h1 ~ p").Should().NotContain(it => string.IsNullOrWhiteSpace(it.TextContent));
    }

    /// <summary>画面のフッターにサーバー接続状態のコンポーネントを配置します。</summary>
    [Fact]
    public void 画面のフッターにサーバー接続状態のコンポーネントを配置します()
    {
        Tested.FindAll("footer [data-testid='health-status']").Should().ContainSingle();
    }

    /// <summary>ログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task ログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します()
    {
        const string 認証結果 = "account-token";
        ArrangeForログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します(認証結果, [開発]);

        await ログインする(認証結果);

        Tested.WaitForAssertion(() => プロジェクトタブ.Get(it => it.ViewModel).Tabs.Select(it => it?.Name).Should().Equal(null, "開発"));
    }

    /// <summary>指定した認証結果でログインしたときに返すプロジェクト一覧を設定します。</summary>
    /// <param name="token">指定の一覧を返すサービスに対応付ける認証結果。</param>
    /// <param name="projects">その認証結果でログインしたときに取得するプロジェクト一覧。</param>
    void ArrangeForログインした利用者のプロジェクト一覧を受け取った認証結果で取得してタブへ渡します(string token, ImmutableArray<Project> projects) =>
        Arrangeプロジェクトサービスの生成(
            it => it == token
                ? ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(projects))
                : ProjectGatewayMocks.Create());

    /// <summary>プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します()
    {
        Arrangeプロジェクト一覧の失敗(new ProjectListUnavailableException(new HttpRequestException()));

        await ログインする();

        Tested.WaitForAssertion(
            () => Tested.Find("[role=alert]").TextContent.Should().Contain("プロジェクト一覧").And.Contain("確認できません"));
    }

    /// <summary>プロジェクト一覧の取得で認証を確認できないと再ログインを案内し認証欄へ未認証を渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧の取得で認証を確認できないと再ログインを案内し認証欄へ未認証を渡します()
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
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト追加の操作を受けるとダイアログを配置します()
    {
        await Arrangeログイン済みの画面();

        await 追加ダイアログを開く();

        Tested.FindComponents<Stub<ProjectRegistrationDialog>>().Should().ContainSingle();
    }

    /// <summary>キャンセルの操作を受けるとダイアログを外します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task キャンセルの操作を受けるとダイアログを外します()
    {
        await Arrange追加ダイアログ();

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnCancel).InvokeAsync());

        Tested.FindComponents<Stub<ProjectRegistrationDialog>>().Should().BeEmpty();
    }

    /// <summary>登録時に認証を確認できないと再ログインを案内します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 登録時に認証を確認できないと再ログインを案内します()
    {
        await Arrange登録に失敗する追加ダイアログ(new AuthenticationRequiredException());

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        Tested.Find("[role=alert]").TextContent.Should().Be("認証を確認できませんでした。もう一度Googleでログインしてください。");
    }

    /// <summary>登録要求が失敗すると、表示中のダイアログに登録失敗を示す状態が渡ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 登録失敗状態をダイアログへ渡します()
    {
        await Arrange登録に失敗する追加ダイアログ(new InvalidOperationException());

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        登録ダイアログ.Get(it => it.IsRegistrationFailed).Should().BeTrue();
    }

    /// <summary>ダイアログから登録すると入力した名前のプロジェクトをタブへ渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task ダイアログから登録すると入力した名前のプロジェクトをタブへ渡します()
    {
        await ArrangeForダイアログから登録すると入力した名前のプロジェクトをタブへ渡します("プロジェクトA");

        await Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.OnRegister).InvokeAsync());

        プロジェクトタブ.Get(it => it.ViewModel).Tabs.Select(it => it?.Name).Should().Equal(null, "プロジェクトA");
    }

    /// <summary>開いた登録ダイアログに指定したプロジェクト名を入力しておきます。</summary>
    /// <param name="projectName">登録操作の前に入力しておくプロジェクト名。</param>
    /// <returns>ログイン済みで指定の名前が入力された登録ダイアログを操作できるようになった時点で完了するタスク。</returns>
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

    /// <summary>モーダルの表示完了前に登録に成功した場合も、終了完了までダイアログを保持します。</summary>
    [Fact]
    public async Task モーダル表示の完了前に登録に成功すると終了完了後にダイアログを除去します()
    {
        var (module, pending, 閉じる呼び出し, 開いたダイアログ, 開く操作) =
            await ArrangeForモーダル表示の完了前に登録に成功すると終了完了後にダイアログを除去します();
        await using var 保留 = pending;

        var 登録 = 保留.操作を記録(Tested.Find(".project-register-button").ClickAsync(new()));
        Tested.WaitForAssertion(() => プロジェクトタブ.Get(it => it.ViewModel).Registration.IsOpen.Should().BeFalse());
        await Tested.InvokeAsync(() =>
        {
            登録.IsCompleted.Should().BeFalse();
            module.VerifyNotInvoke("closeModal");
            Tested.FindAll("dialog").Should().ContainSingle();
        });
        保留.表示を完了();
        await 開く操作.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);
        await 閉じる呼び出し.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);
        await Tested.InvokeAsync(() => { module.VerifyInvoke("closeModal"); });
        module.VerifyInvoke("closeModal").Arguments.Should().ContainSingle().Which.Should().Be(開いたダイアログ);
        Tested.FindAll("dialog").Should().ContainSingle();
        保留.終了を完了();
        await 登録.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);
        Tested.WaitForAssertion(() => Tested.FindAll("dialog").Should().BeEmpty());
    }

    /// <summary>実際のダイアログの表示と終了を保留し、有効なプロジェクト名を入力します。</summary>
    async Task<(BunitJSModuleInterop Module, 保留したダイアログ操作 Pending, Task CloseCalled,
        object? OpenedElement, Task Open)> ArrangeForモーダル表示の完了前に登録に成功すると終了完了後にダイアログを除去します()
    {
        var module = Arrange実際のダイアログ();
        var (show, showCalled) = ArrangeJavaScript呼び出しを保留(module, "showModal");
        var (close, closeCalled) = ArrangeJavaScript呼び出しを保留(module, "closeModal");
        var pending = new 保留したダイアログ操作(show, close);
        try
        {
            await ログインする();
            var open = pending.操作を記録(追加ダイアログを開く());
            await showCalled.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);
            await Tested.InvokeAsync(() => { module.VerifyInvoke("showModal"); });
            var openedElement = module.VerifyInvoke("showModal").Arguments.Should().ContainSingle().Which;
            openedElement.ShouldBeElementReferenceTo(Tested.Find("dialog"));
            Tested.Find("dialog input").Change("プロジェクトA");
            return (module, pending, closeCalled, openedElement, open);
        }
        catch
        {
            await pending.DisposeAsync();
            throw;
        }
    }

    /// <summary>JavaScript呼び出しの開始を通知し、応答を保留します。</summary>
    static (JSRuntimeInvocationHandler Handler, Task Called) ArrangeJavaScript呼び出しを保留(
        BunitJSModuleInterop module, string identifier)
    {
        var called = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = module.SetupVoid(identifier, _ => { called.TrySetResult(); return true; });
        return (handler, called.Task);
    }

    /// <summary>保留した応答と開始済み操作の寿命を管理します。</summary>
    sealed class 保留したダイアログ操作(JSRuntimeInvocationHandler show, JSRuntimeInvocationHandler close) : IAsyncDisposable
    {
        /// <summary>保留した表示応答です。</summary>
        readonly JSRuntimeInvocationHandler show = show;
        /// <summary>保留した終了応答です。</summary>
        readonly JSRuntimeInvocationHandler close = close;
        /// <summary>解放後に完了を待つ操作です。</summary>
        readonly List<Task> operations = [];
        /// <summary>表示応答の解放済み状態です。</summary>
        bool showCompleted;
        /// <summary>終了応答の解放済み状態です。</summary>
        bool closeCompleted;

        /// <summary>開始した操作を後始末の対象として記録します。</summary>
        public Task 操作を記録(Task operation)
        {
            operations.Add(operation);
            return operation;
        }

        /// <summary>保留した表示を完了します。</summary>
        public void 表示を完了()
        {
            show.SetVoidResult();
            showCompleted = true;
        }

        /// <summary>保留した終了を完了します。</summary>
        public void 終了を完了()
        {
            close.SetVoidResult();
            closeCompleted = true;
        }

        /// <summary>未完了の応答を解放し、開始した操作の終了を一定時間待ちます。</summary>
        public async ValueTask DisposeAsync()
        {
            if (!showCompleted) 表示を完了();
            if (!closeCompleted) 終了を完了();
            foreach (var operation in operations) await 保留解除後の操作を待ちます(operation);
        }
    }

    /// <summary>時間内の完了を待ち、それ以降を含めて失敗を観測します。</summary>
    static async Task 保留解除後の操作を待ちます(Task operation)
    {
        _ = operation.ContinueWith(
            static task => _ = task.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
#pragma warning disable xUnit1051 // テストが取り消されても、解放後の処理を待ちます。
        await Task.WhenAny(operation, Task.Delay(TimeSpan.FromSeconds(1), CancellationToken.None));
#pragma warning restore xUnit1051
    }

    /// <summary>キャンセル後は標準モーダルを閉じ終えてからdialog要素を外します。</summary>
    [Fact]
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
    [Fact]
    public async Task 登録通信中にキャンセルした後に成功応答が届いてもダイアログを再表示しません()
    {
        var 応答 = new TaskCompletionSource<Project>(TaskCreationOptions.RunContinuationsAsynchronously);
        var (gateway, pending) = await Arrange登録応答を保留したダイアログ(応答);
        await using var 保留 = pending;

        var 登録 = 保留.操作を記録(Tested.Find(".project-register-button").ClickAsync(new()));
        gateway.ShouldHaveReceivedRegistrationRequest("プロジェクトA", Times.Once());
        var キャンセル = 保留.操作を記録(Tested.Find(".project-cancel-button").ClickAsync(new()));
        保留.終了を完了();
        await キャンセル.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);
        Tested.FindAll("dialog").Should().BeEmpty();

        応答.SetResult(new Project("プロジェクトA"));
        await 登録.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);

        Tested.FindAll("dialog").Should().BeEmpty();
    }

    /// <summary>登録応答を待つ間にキャンセルして開き直すと、先の登録成功後も新しいダイアログと入力を保ちます。</summary>
    [Fact]
    public async Task 登録応答を待つ間にキャンセルして開き直すと先の登録成功後も新しいダイアログと入力を保ちます()
    {
        var 応答 = new TaskCompletionSource<Project>(TaskCreationOptions.RunContinuationsAsynchronously);
        var (_, pending) = await Arrange登録応答を保留したダイアログ(応答);
        await using var 保留 = pending;

        var 登録 = 保留.操作を記録(Tested.Find(".project-register-button").ClickAsync(new()));
        var キャンセル = 保留.操作を記録(Tested.Find(".project-cancel-button").ClickAsync(new()));
        保留.終了を完了();
        await キャンセル.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);
        await 追加ダイアログを開く();
        Tested.Find("dialog input").Change("プロジェクトB");

        応答.SetResult(new Project("プロジェクトA"));
        await 登録.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);

        プロジェクトタブ.Get(it => it.ViewModel).Tabs.Select(it => it?.Name).Should().Equal(null, "プロジェクトA");
        Tested.FindAll("dialog").Should().ContainSingle();
        Tested.Find("dialog input").GetAttribute("value").Should().Be("プロジェクトB");
    }

    /// <summary>登録応答とダイアログ終了、開始済み操作の寿命を管理します。</summary>
    sealed class 保留した登録操作(TaskCompletionSource<Project> response, JSRuntimeInvocationHandler close) : IAsyncDisposable
    {
        /// <summary>解放後に完了を待つ操作です。</summary>
        readonly List<Task> operations = [];
        /// <summary>終了応答の解放済み状態です。</summary>
        bool closeCompleted;

        /// <summary>開始した操作を後始末の対象として記録します。</summary>
        public Task 操作を記録(Task operation)
        {
            operations.Add(operation);
            return operation;
        }

        /// <summary>保留した終了を完了します。</summary>
        public void 終了を完了()
        {
            close.SetVoidResult();
            closeCompleted = true;
        }

        /// <summary>未完了の応答を解放し、開始した操作の終了を待ちます。</summary>
        public async ValueTask DisposeAsync()
        {
            if (!closeCompleted) 終了を完了();
            response.TrySetResult(new Project("プロジェクトA"));
            foreach (var operation in operations) await 保留解除後の操作を待ちます(operation);
        }
    }

    /// <summary>タブで選んだプロジェクトをタブと記録画面の両方へ渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task タブで選んだプロジェクトをタブと記録画面の両方へ渡します()
    {
        await Arrangeログイン済みの画面();

        await プロジェクトを選ぶ(選ぶプロジェクト);

        プロジェクトタブ.Get(it => it.ViewModel).SelectedProject.Should().BeSameAs(選ぶプロジェクト);
        記録画面.Get(it => it.SelectedProject).Should().BeSameAs(選ぶプロジェクト);
    }

    /// <summary>指定のトークンを認証結果として画面に通知し、ログイン処理の完了を待ちます。</summary>
    /// <param name="token">親画面へ通知するテスト用の認証結果。省略時は既定のトークン。</param>
    /// <returns>認証結果の通知による親画面の処理が完了するタスク。</returns>
    Task ログインする(string token = "google-id-token") =>
        Tested.InvokeAsync(() => 認証欄.Get(it => it.OnCredential).InvokeAsync(token));

    /// <summary>ログアウト操作を通知し、セッション終了後の画面にします。</summary>
    /// <returns>親画面へログアウトを通知し、セッション終了処理を完了するタスク。</returns>
    Task ログアウトする() =>
        Tested.InvokeAsync(() => 認証欄.Get(it => it.OnSignOut).InvokeAsync());

    /// <summary>タブの追加操作を通して登録フォームを表示します。</summary>
    /// <returns>追加の操作を通知して登録ダイアログを表示する処理が完了するタスク。</returns>
    Task 追加ダイアログを開く() =>
        Tested.InvokeAsync(() => プロジェクトタブ.Get(it => it.OnAddProject).InvokeAsync());

    /// <summary>登録ダイアログへの名前の入力を通知し、親画面の下書きを更新します。</summary>
    /// <param name="name">登録フォームの下書きへ設定するプロジェクト名。</param>
    /// <returns>親画面への変更通知を処理し、下書きを更新する処理が完了するタスク。</returns>
    Task プロジェクト名を入力する(string name) =>
        Tested.InvokeAsync(() => 登録ダイアログ.Get(it => it.ProjectNameChanged).InvokeAsync(name));

    /// <summary>タブから選択通知を送り、親画面の選択先を変更します。</summary>
    /// <param name="project">タブ上で選択するプロジェクト。null は未指定タブを表します。</param>
    /// <returns>親画面への選択通知を処理するタスク。</returns>
    Task プロジェクトを選ぶ(Project? project) =>
        Tested.InvokeAsync(() => プロジェクトタブ.Get(it => it.OnSelectProject).InvokeAsync(project));

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定した例外で登録が失敗するサービスを使うフォームを用意します。</summary>
    /// <param name="error">プロジェクトの登録操作で返す例外。</param>
    /// <returns>登録が指定の例外で失敗するログイン済みのダイアログを操作できる時点で完了するタスク。</returns>
    async Task Arrange登録に失敗する追加ダイアログ(Exception error)
    {
        var gateway = ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(ImmutableArray<Project>.Empty));
        gateway.FailRegistration(error);
        Arrangeプロジェクトサービスの生成(_ => gateway);
        await Arrange追加ダイアログ();
    }

    /// <summary>既定の利用者がログインした画面を用意します。</summary>
    /// <returns>既定の利用者でログイン済みの画面を操作できるようになった時点で完了するタスク。</returns>
    Task Arrangeログイン済みの画面() => ログインする();

    /// <summary>既定の利用者がログインして追加ダイアログを開いた状態を用意します。</summary>
    /// <returns>ログイン済みで追加ダイアログが開いた時点で完了するタスク。</returns>
    async Task Arrange追加ダイアログ()
    {
        await Arrangeログイン済みの画面();
        await 追加ダイアログを開く();
    }

    /// <summary>登録応答を保留し、実際のダイアログにプロジェクト名を入力します。</summary>
    async Task<(IProjectGateway Gateway, 保留した登録操作 Pending)>
        Arrange登録応答を保留したダイアログ(TaskCompletionSource<Project> response)
    {
        var gateway = ProjectGatewayMocks.Create();
        gateway.RespondWithRegistration(response.Task);
        Arrangeプロジェクトサービスの生成(_ => gateway);
        var (_, close, _) = await Arrange実際のダイアログを開きます();
        var pending = new 保留した登録操作(response, close);
        try
        {
            Tested.Find("dialog input").Change("プロジェクトA");
            return (gateway, pending);
        }
        catch
        {
            await pending.DisposeAsync();
            throw;
        }
    }

    /// <summary>実際の登録ダイアログを開き、閉じる処理を後から完了できるようにします。</summary>
    async Task<(BunitJSModuleInterop Module, JSRuntimeInvocationHandler Close, object? OpenedElement)>
        Arrange実際のダイアログを開きます()
    {
        var module = Arrange実際のダイアログ();
        module.SetupVoid("showModal", _ => true).SetVoidResult();
        var close = module.SetupVoid("closeModal", _ => true);
        await Arrange追加ダイアログ();

        var openedElement = module.VerifyInvoke("showModal").Arguments.Should().ContainSingle().Which;
        openedElement.ShouldBeElementReferenceTo(Tested.Find("dialog"));
        return (module, close, openedElement);
    }

    /// <summary>登録ダイアログのスタブを外し、JavaScriptモジュールを準備します。</summary>
    BunitJSModuleInterop Arrange実際のダイアログ()
    {
        var dialogFactory = context.ComponentFactories.Single(it => it.CanCreate(typeof(ProjectRegistrationDialog)));
        context.ComponentFactories.Remove(dialogFactory);
        return context.JSInterop.SetupModule("./project-registration-dialog.js");
    }

    /// <summary>認証結果ごとにどの記録サービスを使うかをテスト側で指定します。</summary>
    /// <param name="create">ログイン時の認証結果からテスト用記録サービスを生成する関数。</param>
    void Arrange記録サービスの生成(Func<string, ITimeRecordGateway> create) =>
        context.Services.AddSingleton(create);

    /// <summary>画面描画前に、環境設定から指定の注記を取得できるようにします。</summary>
    /// <param name="notice">環境注記として設定する未加工の文字列。</param>
    void Arrange環境注記を設定する(string notice) =>
        context.Services.AddSingleton<IConfiguration>(new ConfigurationManager { ["EnvironmentNotice"] = notice });

    /// <summary>ログイン時に生成されるプロジェクトサービスをテスト用に差し替えます。</summary>
    /// <param name="create">ログイン時の認証結果からテスト用プロジェクトサービスを生成する関数。</param>
    void Arrangeプロジェクトサービスの生成(Func<string, IProjectGateway> create) =>
        context.Services.AddSingleton(create);

    /// <summary>ログイン後の一覧取得が指定の例外で失敗する応答を用意します。</summary>
    /// <param name="error">ログイン後のプロジェクト一覧取得で返す例外。</param>
    void Arrangeプロジェクト一覧の失敗(Exception error) =>
        Arrangeプロジェクトサービスの生成(_ => ProjectGatewayMocks.CreateWithListResponse(Task.FromException<ImmutableArray<Project>>(error)));
}
