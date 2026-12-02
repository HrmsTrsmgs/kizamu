using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Authentication;

/// <summary>ログイン、ログアウト、失効通知と、遅れて到着するセッションの応答を検証します。</summary>
public sealed class RecordingSessionViewModelTests
{
    /// <summary>記録サービスの生成に渡された認証結果です。</summary>
    readonly List<string> 記録のトークン = [];
    /// <summary>プロジェクトサービスの生成に渡された認証結果です。</summary>
    readonly List<string> プロジェクトのトークン = [];
    /// <summary>ケースに応じて各セッションに記録サービスを生成する処理です。</summary>
    Func<string, ITimeRecordGateway> createTimeRecords = _ => Mock.Of<ITimeRecordGateway>();
    /// <summary>必要に応じてケースの一覧や登録結果を返すサービスの生成元です。</summary>
    Func<string, IProjectGateway> createProjects = _ => ProjectGatewayMocks.Create();
    /// <summary>ログイン状態を管理する検証対象です。</summary>
    readonly RecordingSessionViewModel tested;

    /// <summary>トークンと、ログインのたびに生成する接続先を観測できるモデルを用意します。</summary>
    public RecordingSessionViewModelTests()
    {
        tested = new(
            token =>
            {
                記録のトークン.Add(token);
                return createTimeRecords(token);
            },
            token =>
            {
                プロジェクトのトークン.Add(token);
                return createProjects(token);
            });
    }

    /// <summary>ログイン済みのケースで現在のセッションを取得します。</summary>
    RecordingViewSession CurrentSession => tested.Session ?? throw new InvalidOperationException("Sign in before accessing the current session.");

    /// <summary>未ログインの初期状態にはセッションと再ログイン案内がありません。</summary>
    [Fact]
    public void 未ログインの初期状態にはセッションと再ログイン案内がありません()
    {
        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>初回とログアウト後のログインでそれぞれ受け取ったトークンを二つのサービスの生成に渡します。</summary>
    [Fact]
    public async Task 初回と再ログインの認証結果をそれぞれ二つのサービスの生成に渡します()
    {
        await tested.SignInAsync("first-id-token");
        tested.SignOut();

        await tested.SignInAsync("next-id-token");

        記録のトークン.Should().Equal("first-id-token", "next-id-token");
        プロジェクトのトークン.Should().Equal("first-id-token", "next-id-token");
    }

    /// <summary>初回の一覧応答に含まれるプロジェクトは現在のセッションのタブへ入ります。</summary>
    [Fact]
    public async Task ログインすると指定された利用者のプロジェクト一覧を読み込みます()
    {
        createProjects = token => 一覧を返す(Task.FromResult<ImmutableArray<Project>>([new(token)]));

        await tested.SignInAsync("account-project");

        CurrentSession.ProjectTabs.Projects.Should().ContainSingle().Which.Name.Should().Be("account-project");
    }

    /// <summary>一覧取得の応答を待つ間に再び認証結果が届いても初回のセッションと要求を保ちます。</summary>
    [Fact]
    public async Task 一覧取得中に別の認証通知が届いても最初のセッションを保ちます()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = 一覧を返す(応答.Task);
        createProjects = _ => gateway;
        var 最初のログイン = tested.SignInAsync("first-token");
        var 最初のセッション = CurrentSession;

        await tested.SignInAsync("second-notification");
        応答.SetResult([new("開発")]);
        await 最初のログイン;

        CurrentSession.Should().BeSameAs(最初のセッション);
        記録のトークン.Should().Equal("first-token");
        プロジェクトのトークン.Should().Equal("first-token");
        一覧要求の回数を確認する(gateway, Times.Once());
    }

    /// <summary>一覧取得が終わった後に再び認証結果が届いても記録画面を作り直しません。</summary>
    [Fact]
    public async Task 認証済みの間の認証通知ではセッションを作り直しません()
    {
        await tested.SignInAsync("first-token");
        var 最初のセッション = CurrentSession;

        await tested.SignInAsync("second-notification");

        CurrentSession.Should().BeSameAs(最初のセッション);
    }

    /// <summary>通常のログアウトでは現在のセッションを手放し再認証は案内しません。</summary>
    [Fact]
    public async Task ログアウトすると現在のセッションを手放し再認証は案内しません()
    {
        await tested.SignInAsync("first-token");

        tested.SignOut();

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>ログアウト後にログインしても以前の記録画面を再利用しません。</summary>
    [Fact]
    public async Task 再ログインすると新しい記録画面を用意します()
    {
        await tested.SignInAsync("first-token");
        var 前のセッション = CurrentSession;
        tested.SignOut();

        await tested.SignInAsync("next-token");

        CurrentSession.Recorder.Should().NotBeSameAs(前のセッション.Recorder);
    }

    /// <summary>ログインし直した登録フォームには以前の下書きを引き継ぎません。</summary>
    [Fact]
    public async Task 再ログインすると登録フォームの下書きは空です()
    {
        await tested.SignInAsync("first-token");
        CurrentSession.ProjectTabs.Registration.Open();
        CurrentSession.ProjectTabs.Registration.ProjectName = "前の下書き";
        tested.SignOut();

        await tested.SignInAsync("next-token");
        CurrentSession.ProjectTabs.Registration.Open();

        CurrentSession.ProjectTabs.Registration.ProjectName.Should().BeEmpty();
    }

    /// <summary>以前の利用者の一覧と選択は新しいセッションへ渡しません。</summary>
    [Fact]
    public async Task 再ログインすると以前のプロジェクト一覧と選択を引き継ぎません()
    {
        await tested.SignInAsync("first-token");
        var tabs = CurrentSession.ProjectTabs;
        tabs.Registration.Open();
        tabs.Registration.ProjectName = "前のプロジェクト";
        await tabs.Registration.RegisterAsync();
        tabs.SelectProject(tabs.Projects.Single());
        tested.SignOut();

        await tested.SignInAsync("next-token");

        CurrentSession.ProjectTabs.Projects.Should().BeEmpty();
        CurrentSession.ProjectTabs.SelectedProject.Should().BeNull();
    }

    /// <summary>現在のセッションの認証切れを受けるとセッションを閉じ案内を有効にします。</summary>
    [Fact]
    public async Task 現在の認証切れを受けると再ログインを案内します()
    {
        await tested.SignInAsync("first-token");

        tested.RequireAuthentication(CurrentSession);

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>現在の認証が切れた後にログインし直すと案内を解除します。</summary>
    [Fact]
    public async Task 再認証後のログインでは案内を解除します()
    {
        await tested.SignInAsync("first-token");
        tested.RequireAuthentication(CurrentSession);

        await tested.SignInAsync("next-token");

        tested.Session.Should().NotBeNull();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>ログアウトしたセッションの失効通知は案内を出しません。</summary>
    [Fact]
    public async Task ログアウト後に旧セッションから失効通知が届いても案内しません()
    {
        await tested.SignInAsync("first-token");
        var 前のセッション = CurrentSession;
        tested.SignOut();

        tested.RequireAuthentication(前のセッション);

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>前のセッションの失効通知は後のセッションを閉じたり案内を残したりしません。</summary>
    [Fact]
    public async Task 再ログイン後に古い失効通知が届いても現在のセッションを保ちます()
    {
        await tested.SignInAsync("first-token");
        var 前のセッション = CurrentSession;
        tested.SignOut();
        await tested.SignInAsync("next-token");
        var 今のセッション = CurrentSession;

        tested.RequireAuthentication(前のセッション);

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
        tested.SignOut();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>同じ記録サービスを使っても別のログインの失効通知として扱います。</summary>
    [Fact]
    public async Task 同じ記録サービスを使う別セッションでも古い失効通知は無視します()
    {
        var service = Mock.Of<ITimeRecordGateway>();
        createTimeRecords = _ => service;
        await tested.SignInAsync("first-token");
        var 前のセッション = CurrentSession;
        tested.SignOut();
        await tested.SignInAsync("next-token");
        var 今のセッション = CurrentSession;

        tested.RequireAuthentication(前のセッション);

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>プロジェクト一覧の正常な遅延応答は以前のセッションのタブだけを更新します。</summary>
    [Fact]
    public async Task 以前のプロジェクト一覧が後から届いても新しい一覧に混ざりません()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        createProjects = token => token == "first-token"
            ? 一覧を返す(応答.Task)
            : 一覧を返す(Task.FromResult<ImmutableArray<Project>>([new("今の一覧")]));
        var 前のログイン = tested.SignInAsync("first-token");
        var 前のセッション = CurrentSession;
        tested.SignOut();
        await tested.SignInAsync("next-token");

        応答.SetResult([new("前の一覧")]);
        await 前のログイン;

        前のセッション.ProjectTabs.Projects.Should().ContainSingle().Which.Name.Should().Be("前の一覧");
        CurrentSession.ProjectTabs.Projects.Should().ContainSingle().Which.Name.Should().Be("今の一覧");
    }

    /// <summary>一覧取得の通信失敗でプロジェクト一覧だけが未確認となります。</summary>
    [Fact]
    public async Task 一覧を通信で取得できなかった場合はセッションを保ちます()
    {
        createProjects = _ => 一覧を返す(Task.FromException<ImmutableArray<Project>>(new ProjectListUnavailableException(new InvalidOperationException())));

        await tested.SignInAsync("first-token");

        CurrentSession.ProjectTabs.IsListUnconfirmed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>プロジェクト一覧の認証拒否は現在のセッションの失効を通知します。</summary>
    [Fact]
    public async Task 一覧の認証切れにより再ログインを案内します()
    {
        createProjects = _ => 一覧を返す(Task.FromException<ImmutableArray<Project>>(new AuthenticationRequiredException()));

        await tested.SignInAsync("first-token");

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>前の一覧取得が認証切れになっても新しいセッションは閉じません。</summary>
    [Fact]
    public async Task 以前の一覧が後から認証エラーになっても新しいセッションを保ちます()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        createProjects = token => token == "first-token" ? 一覧を返す(応答.Task) : ProjectGatewayMocks.Create();
        var 前のログイン = tested.SignInAsync("first-token");
        tested.SignOut();
        await tested.SignInAsync("next-token");
        var 今のセッション = CurrentSession;

        応答.SetException(new AuthenticationRequiredException());
        await 前のログイン;

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>前の一覧取得の通信失敗はそのセッションのタブだけを未確認にします。</summary>
    [Fact]
    public async Task 以前の一覧の通信失敗は新しいセッションの一覧を未確認にしません()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        createProjects = token => token == "first-token" ? 一覧を返す(応答.Task) : ProjectGatewayMocks.Create();
        var 前のログイン = tested.SignInAsync("first-token");
        var 前のセッション = CurrentSession;
        tested.SignOut();
        await tested.SignInAsync("next-token");

        応答.SetException(new ProjectListUnavailableException(new InvalidOperationException()));
        await 前のログイン;

        前のセッション.ProjectTabs.IsListUnconfirmed.Should().BeTrue();
        CurrentSession.ProjectTabs.IsListUnconfirmed.Should().BeFalse();
    }

    /// <summary>一覧取得で分類対象外の例外が発生すると呼び出し元へ伝えます。</summary>
    [Fact]
    public async Task 一覧取得の分類対象外の例外はそのまま伝えます()
    {
        var error = new InvalidOperationException();
        createProjects = _ => 一覧を返す(Task.FromException<ImmutableArray<Project>>(error));

        var ログイン = () => tested.SignInAsync("first-token");

        (await ログイン.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(error);
        CurrentSession.ProjectTabs.IsListUnconfirmed.Should().BeFalse();
    }

    /// <summary>プロジェクト登録が認証切れで失敗すると再ログインを案内します。</summary>
    [Fact]
    public async Task 現在のセッションの登録で認証切れになると再ログインを案内します()
    {
        createProjects = _ => 登録が失敗する(new AuthenticationRequiredException());
        await tested.SignInAsync("first-token");

        await tested.RegisterProjectAsync(CurrentSession);

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>登録が通常失敗の場合は再認証を要求しません。</summary>
    [Fact]
    public async Task 通常の登録失敗ではセッションを保ちます()
    {
        createProjects = _ => 登録が失敗する(new InvalidOperationException());
        await tested.SignInAsync("first-token");

        await tested.RegisterProjectAsync(CurrentSession);

        CurrentSession.ProjectTabs.Registration.IsRegistrationFailed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>前のセッションの登録が認証切れになっても今のセッションを閉じません。</summary>
    [Fact]
    public async Task 以前の登録が後から認証エラーになっても新しいセッションを保ちます()
    {
        var 応答 = new TaskCompletionSource<Project>(TaskCreationOptions.RunContinuationsAsynchronously);
        createProjects = token => token == "first-token" ? 登録の応答を設定する(応答.Task) : ProjectGatewayMocks.Create();
        await tested.SignInAsync("first-token");
        var 前の登録 = tested.RegisterProjectAsync(CurrentSession);
        tested.SignOut();
        await tested.SignInAsync("next-token");
        var 今のセッション = CurrentSession;

        応答.SetException(new AuthenticationRequiredException());
        await 前の登録;

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>指定した失敗または保留中の応答に対応する一覧取得サービスを作ります。</summary>
    static IProjectGateway 一覧を返す(Task<ImmutableArray<Project>> response)
    {
        var gateway = ProjectGatewayMocks.Create();
        Mock.Get(gateway).Setup(it => it.GetProjectsAsync()).Returns(response);
        return gateway;
    }

    /// <summary>一覧取得の回数が期待どおりかを確認します。</summary>
    static void 一覧要求の回数を確認する(IProjectGateway gateway, Times times) =>
        Mock.Get(gateway).Verify(it => it.GetProjectsAsync(), times);

    /// <summary>登録の応答を後から完了できるプロジェクトサービスを作ります。</summary>
    static IProjectGateway 登録の応答を設定する(Task<Project> response)
    {
        var gateway = ProjectGatewayMocks.Create();
        Mock.Get(gateway).Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).Returns(response);
        return gateway;
    }

    /// <summary>登録要求だけが指定した失敗となるサービスを用意します。</summary>
    static IProjectGateway 登録が失敗する(Exception error) =>
        登録の応答を設定する(Task.FromException<Project>(error));
}
