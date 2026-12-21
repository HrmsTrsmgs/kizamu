using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Authentication;

/// <summary>ログイン、ログアウト、失効通知と、遅れて到着するセッションの応答を検証します。</summary>
public sealed class RecordingSessionViewModelTests
{
    /// <summary>最初のセッションに通常渡す認証結果です。</summary>
    const string 最初のトークン = "first-token";
    /// <summary>次のログインで渡す異なる認証結果です。</summary>
    const string 次のトークン = "next-token";
    /// <summary>通常の一覧取得で返すプロジェクトです。</summary>
    readonly Project 開発 = new("開発");
    /// <summary>終了対象として指定する登録済みのプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");
    /// <summary>終了操作を検証する場合に一覧から取得する通常の進行中の記録です。</summary>
    readonly TimeRecord 進行中の記録 = TimeRecord.Start(DateTimeOffset.Parse("2026-08-01T09:00:00Z"));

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

    /// <summary>ログイン時の認証結果を観測でき、記録・プロジェクトの応答を制御できる未ログイン状態のモデルを用意します。</summary>
    public RecordingSessionViewModelTests()
    {
        tested =
            new(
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
    /// <exception cref="InvalidOperationException">ログイン済みのセッションが存在しない場合。</exception>
    RecordingViewSession CurrentSession => tested.Session ?? throw new InvalidOperationException("Sign in before accessing the current session.");

    /// <summary>未ログインの初期状態にはセッションと再ログイン案内がありません。</summary>
    [Fact]
    public void 未ログインの初期状態にはセッションと再ログイン案内がありません()
    {
        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>初回とログアウト後のログインでそれぞれ受け取ったトークンを二つのサービスの生成に渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task ログインすると指定された利用者のプロジェクト一覧を読み込みます()
    {
        ArrangeForログインすると指定された利用者のプロジェクト一覧を読み込みます();

        await tested.SignInAsync("account-project");

        CurrentSession.ProjectTabs.Tabs.Select(it => it?.Name).Should().Equal(null, "account-project");
    }

    /// <summary>ログインのトークンによって異なるプロジェクトが返るサービスを用意します。</summary>
    void ArrangeForログインすると指定された利用者のプロジェクト一覧を読み込みます() =>
        createProjects = token => ProjectGatewayMocks.CreateWithListResponse(Task.FromResult<ImmutableArray<Project>>([new(token)]));

    /// <summary>一覧取得の応答を待つ間に再び認証結果が届いても初回のセッションと要求を保ちます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧取得中に別の認証通知が届いても最初のセッションを保ちます()
    {
        var (応答, gateway) = Arrange一覧応答の保留();

        var 最初のログイン = tested.SignInAsync(最初のトークン);
        var 最初のセッション = CurrentSession;

        await tested.SignInAsync("second-notification");
        応答.SetResult([開発]);
        await 最初のログイン;

        CurrentSession.Should().BeSameAs(最初のセッション);
        記録のトークン.Should().Equal("first-token");
        プロジェクトのトークン.Should().Equal("first-token");
        gateway.ShouldHaveReceivedListRequest(Times.Once());
    }

    /// <summary>一覧取得が終わった後に再び認証結果が届いても記録画面を作り直しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証済みの間の認証通知ではセッションを作り直しません()
    {
        await Arrangeログイン済みのセッション();
        var 最初のセッション = CurrentSession;

        await tested.SignInAsync("second-notification");

        CurrentSession.Should().BeSameAs(最初のセッション);
    }

    /// <summary>通常のログアウトでは現在のセッションを手放し再認証は案内しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task ログアウトすると現在のセッションを手放し再認証は案内しません()
    {
        await Arrangeログイン済みのセッション();

        tested.SignOut();

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>ログアウト後にログインしても以前の記録画面を再利用しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 再ログインすると新しい記録画面を用意します()
    {
        await tested.SignInAsync(最初のトークン);
        var 前のセッション = CurrentSession;
        tested.SignOut();

        await tested.SignInAsync(次のトークン);

        CurrentSession.Recorder.Should().NotBeSameAs(前のセッション.Recorder);
    }

    /// <summary>ログインし直した登録フォームには以前の下書きを引き継ぎません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 再ログインすると登録フォームの下書きは空です()
    {
        await Arrangeログイン後の登録フォーム("前の下書き");

        tested.SignOut();

        await tested.SignInAsync(次のトークン);
        CurrentSession.ProjectTabs.Registration.Open();

        CurrentSession.ProjectTabs.Registration.ProjectName.Should().BeEmpty();
    }

    /// <summary>以前の利用者の一覧と選択は新しいセッションへ渡しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 再ログインすると以前のプロジェクト一覧と選択を引き継ぎません()
    {
        await ArrangeFor再ログインすると以前のプロジェクト一覧と選択を引き継ぎません("前のプロジェクト");

        tested.SignOut();

        await tested.SignInAsync(次のトークン);

        CurrentSession.ProjectTabs.Tabs.Should().ContainSingle().Which.Should().BeNull();
        CurrentSession.ProjectTabs.SelectedProject.Should().BeNull();
    }

    /// <summary>先のセッションで指定したプロジェクトを登録し、そのプロジェクトが選択されている状態にします。</summary>
    /// <param name="projectName">先のログイン中に登録して選択状態にするプロジェクトの名前。</param>
    /// <returns>最初のセッションで指定のプロジェクトが登録・選択済みになった時点で完了するタスク。</returns>
    async Task ArrangeFor再ログインすると以前のプロジェクト一覧と選択を引き継ぎません(string projectName)
    {
        var tabs = await Arrangeログイン後の登録フォーム(projectName);
        await tabs.Registration.RegisterAsync();
        tabs.SelectProject(tabs.Tabs.Single(it => it is not null));
    }

    /// <summary>現在のセッションの認証切れを受けるとセッションを閉じ案内を有効にします。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 現在の認証切れを受けるとセッションを閉じ再ログインを案内します()
    {
        await Arrangeログイン済みのセッション();

        tested.RequireAuthentication(CurrentSession);

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>現在の認証が切れた後にログインし直すとセッションを開き、再ログイン案内を解除することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 再認証後のログインではセッションを開き案内を解除します()
    {
        await ArrangeFor再認証後のログインではセッションを開き案内を解除します();

        await tested.SignInAsync(次のトークン);

        tested.Session.Should().NotBeNull();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>通常のセッションが認証切れになった状態を用意します。</summary>
    /// <returns>通常のセッションが認証切れとなり、再ログインが必要な状態になった時点で完了するタスク。</returns>
    async Task ArrangeFor再認証後のログインではセッションを開き案内を解除します()
    {
        await Arrangeログイン済みのセッション();
        tested.RequireAuthentication(CurrentSession);
    }

    /// <summary>ログアウトしたセッションの失効通知は案内を出しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task ログアウト後に旧セッションから失効通知が届いても案内しません()
    {
        await tested.SignInAsync(最初のトークン);
        var 前のセッション = CurrentSession;
        tested.SignOut();

        tested.RequireAuthentication(前のセッション);

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>前のセッションの失効通知は後のセッションを閉じたり案内を残したりしません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 再ログイン後に古い失効通知が届いても現在のセッションを保ちます()
    {
        await tested.SignInAsync(最初のトークン);
        var 前のセッション = CurrentSession;
        tested.SignOut();
        await tested.SignInAsync(次のトークン);
        var 今のセッション = CurrentSession;

        tested.RequireAuthentication(前のセッション);

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
        tested.SignOut();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>同じ記録サービスを使っても別のログインの失効通知として扱います。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 同じ記録サービスを使う別セッションでも古い失効通知は無視します()
    {
        ArrangeFor同じ記録サービスを使う別セッションでも古い失効通知は無視します();

        await tested.SignInAsync(最初のトークン);
        var 前のセッション = CurrentSession;
        tested.SignOut();
        await tested.SignInAsync(次のトークン);
        var 今のセッション = CurrentSession;

        tested.RequireAuthentication(前のセッション);

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>初回・再ログインに同じ記録サービスのインスタンスを提供します。</summary>
    void ArrangeFor同じ記録サービスを使う別セッションでも古い失効通知は無視します()
    {
        var service = Mock.Of<ITimeRecordGateway>();
        createTimeRecords = _ => service;
    }

    /// <summary>プロジェクト一覧の正常な遅延応答は以前のセッションのタブだけを更新します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 以前のプロジェクト一覧が後から届いても新しい一覧に混ざりません()
    {
        var 応答 = Arrange前の一覧応答の保留([new("今の一覧")]);
        var 前のログイン = tested.SignInAsync(最初のトークン);
        var 前のセッション = CurrentSession;
        tested.SignOut();
        await tested.SignInAsync(次のトークン);

        応答.SetResult([new("前の一覧")]);
        await 前のログイン;

        前のセッション.ProjectTabs.Tabs.Select(it => it?.Name).Should().Equal(null, "前の一覧");
        CurrentSession.ProjectTabs.Tabs.Select(it => it?.Name).Should().Equal(null, "今の一覧");
    }

    /// <summary>一覧取得の通信失敗で一覧を未確認にし、セッションを保ち再認証は要求しないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧の通信失敗では一覧を未確認にしてセッションを保ち再認証を要求しません()
    {
        Arrange一覧取得の失敗(new ProjectListUnavailableException(new InvalidOperationException()));

        await tested.SignInAsync(最初のトークン);

        CurrentSession.ProjectTabs.IsListUnconfirmed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>プロジェクト一覧で認証が拒否されると現在のセッションを閉じ、再ログインを案内することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧の認証切れでセッションを閉じ再ログインを案内します()
    {
        Arrange一覧取得の失敗(new AuthenticationRequiredException());

        await tested.SignInAsync(最初のトークン);

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>初回一覧の取得中に登録が成功しても、一覧の認証切れを受けた時点で再ログインが必要になります。</summary>
    /// <returns>一覧の認証切れ後にセッションと再ログイン案内を確認するまでのタスク。</returns>
    [Fact]
    public async Task 登録成功後に一覧の認証が切れるとセッションを閉じ再ログインを案内します()
    {
        var (一覧取得, 一覧応答, 登録, 登録応答) = Arrange一覧取得と登録の応答待ち();

        登録応答.SetResult(開発);
        await 登録;
        一覧応答.SetException(new AuthenticationRequiredException());
        await 一覧取得;

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>初回一覧の認証切れで閉じたセッションは、遅れて登録が成功しても復帰しません。</summary>
    /// <returns>一覧の認証切れ直後と登録成功後にセッションと再ログイン案内を確認するまでのタスク。</returns>
    [Fact]
    public async Task 一覧の認証切れ後に登録が成功してもセッションを閉じたまま再ログインの案内を保ちます()
    {
        var (一覧取得, 一覧応答, 登録, 登録応答) = Arrange一覧取得と登録の応答待ち();

        一覧応答.SetException(new AuthenticationRequiredException());
        await 一覧取得;
        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();

        登録応答.SetResult(開発);
        await 登録;
        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>初回一覧の取得中に登録が通常の失敗で終わっても、一覧の認証切れを受けた時点で再ログインが必要になります。</summary>
    /// <returns>一覧の認証切れ後にセッションと再ログイン案内を確認するまでのタスク。</returns>
    [Fact]
    public async Task 登録の通常失敗後に一覧の認証が切れるとセッションを閉じ再ログインを案内します()
    {
        var (一覧取得, 一覧応答, 登録, 登録応答) = Arrange一覧取得と登録の応答待ち();

        登録応答.SetException(new InvalidOperationException());
        await 登録;
        一覧応答.SetException(new AuthenticationRequiredException());
        await 一覧取得;

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>初回一覧の認証切れで閉じたセッションは、遅れて登録が通常の失敗で終わっても復帰しません。</summary>
    /// <returns>一覧の認証切れ直後と登録失敗後にセッションと再ログイン案内を確認するまでのタスク。</returns>
    [Fact]
    public async Task 一覧の認証切れ後に登録が通常失敗してもセッションを閉じたまま再ログインの案内を保ちます()
    {
        var (一覧取得, 一覧応答, 登録, 登録応答) = Arrange一覧取得と登録の応答待ち();

        一覧応答.SetException(new AuthenticationRequiredException());
        await 一覧取得;
        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();

        登録応答.SetException(new InvalidOperationException());
        await 登録;
        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>前の一覧取得が認証切れになっても新しいセッションは閉じません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 以前の一覧が後から認証エラーになっても新しいセッションを保ちます()
    {
        var 応答 = Arrange前の一覧応答の保留();
        var 前のログイン = tested.SignInAsync(最初のトークン);
        tested.SignOut();
        await tested.SignInAsync(次のトークン);
        var 今のセッション = CurrentSession;

        応答.SetException(new AuthenticationRequiredException());
        await 前のログイン;

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>前の一覧取得の通信失敗はそのセッションのタブだけを未確認にします。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 以前の一覧の通信失敗は新しいセッションの一覧を未確認にしません()
    {
        var 応答 = Arrange前の一覧応答の保留();
        var 前のログイン = tested.SignInAsync(最初のトークン);
        var 前のセッション = CurrentSession;
        tested.SignOut();
        await tested.SignInAsync(次のトークン);

        応答.SetException(new ProjectListUnavailableException(new InvalidOperationException()));
        await 前のログイン;

        前のセッション.ProjectTabs.IsListUnconfirmed.Should().BeTrue();
        CurrentSession.ProjectTabs.IsListUnconfirmed.Should().BeFalse();
    }

    /// <summary>一覧取得の分類対象外の失敗では一覧を未確認とせず、元の例外を呼び出し元へ伝えることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧取得の分類対象外の例外は一覧を未確認にせずそのまま伝えます()
    {
        var error = new InvalidOperationException();
        Arrange一覧取得の失敗(error);

        var ログイン = () => tested.SignInAsync(最初のトークン);

        (await ログイン.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(error);
        CurrentSession.ProjectTabs.IsListUnconfirmed.Should().BeFalse();
    }

    /// <summary>以前のセッションの記録取得が認証切れになっても今のセッションを保ちます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 以前の記録一覧が後から認証エラーになっても新しいセッションを保ちます()
    {
        var (応答, 前の記録取得, 今のセッション) =
            await ArrangeFor以前の記録一覧が後から認証エラーになっても新しいセッションを保ちます();

        応答.SetException(new AuthenticationRequiredException());
        await 前の記録取得;

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>最初の記録一覧取得を保留したまま再ログインし、以前の応答と新しいセッションを返します。</summary>
    /// <returns>前のセッションの記録一覧応答を完了する完了源、その一覧取得処理、および再ログイン後の新しいセッションを返すタスク。</returns>
    async Task<(
        TaskCompletionSource<ImmutableArray<TimeRecord>> 応答,
        Task 前の記録取得,
        RecordingViewSession 今のセッション)>
        ArrangeFor以前の記録一覧が後から認証エラーになっても新しいセッションを保ちます()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<TimeRecord>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = new Mock<ITimeRecordGateway>();
        gateway.Setup(it => it.GetTimeRecordsAsync()).Returns(応答.Task);
        createTimeRecords = _ => gateway.Object;

        await tested.SignInAsync(最初のトークン);
        var 前の記録取得 = tested.LoadRecordsAsync(CurrentSession);
        tested.SignOut();
        await tested.SignInAsync(次のトークン);
        return (応答, 前の記録取得, CurrentSession);
    }

    /// <summary>記録の開始または終了の通常エラーでは記録状態を未確認にし、セッションを保ちます。</summary>
    /// <param name="終了操作">true なら進行中の記録の終了、false なら空の一覧での開始の通信失敗を検証します。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task 記録操作の通常エラーではセッションを保ち記録状態を未確認にします(bool 終了操作)
    {
        await ArrangeFor記録操作の通常エラーではセッションを保ち記録状態を未確認にします(終了操作);
        var セッション = CurrentSession;

        await tested.ToggleRecordingAsync(セッション);

        CurrentSession.Should().BeSameAs(セッション);
        セッション.Recorder.IsStateUnconfirmed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>記録状態を取得済みにし、開始または終了の通信だけを失敗させます。</summary>
    /// <param name="終了操作">true なら終了操作だけ、false なら開始操作だけが通信例外で失敗する応答を設定します。</param>
    /// <returns>ログイン済みで記録一覧が取得済み、指定の記録操作は通信失敗になる状態で完了するタスク。</returns>
    async Task ArrangeFor記録操作の通常エラーではセッションを保ち記録状態を未確認にします(bool 終了操作)
    {
        var gateway = new Mock<ITimeRecordGateway>();
        var error = new HttpRequestException();
        if (終了操作)
        {
            gateway.Setup(it => it.GetTimeRecordsAsync()).ReturnsAsync([進行中の記録]);
            gateway.Setup(it => it.EndTimeRecordAsync(進行中の記録)).ThrowsAsync(error);
        }
        else
        {
            gateway.Setup(it => it.GetTimeRecordsAsync()).ReturnsAsync([]);
            gateway.Setup(it => it.StartTimeRecordAsync()).ThrowsAsync(error);
        }
        createTimeRecords = _ => gateway.Object;
        await Arrangeログイン済みのセッション();
        await tested.LoadRecordsAsync(CurrentSession);
    }

    /// <summary>終了対象のプロジェクトに進行中の記録がないとき、開始要求を送らないことを確かめます。</summary>
    /// <returns>終了操作と開始要求の有無の検証が完了するまでのタスク。</returns>
    [Fact]
    public async Task 待機中のプロジェクトを指定して終了しても記録を開始しません()
    {
        var 記録サービス = await Arrange調査の記録一覧を取得したセッション(記録中: false);

        await tested.EndRecordingAsync(CurrentSession, 調査);

        記録サービス.StartProjectRequests.Should().BeEmpty();
    }

    /// <summary>指定したプロジェクトの終了要求で現在の認証が失効したとき、セッションを閉じて再ログインを案内します。</summary>
    /// <returns>終了要求に対する認証エラーとセッション状態の検証が完了するまでのタスク。</returns>
    [Fact]
    public async Task 現在のセッションでプロジェクトを指定して終了するときに認証が切れるとセッションを閉じ再ログインを案内します()
    {
        var 記録サービス = await Arrange調査の記録一覧を取得したセッション(記録中: true);
        記録サービス.EndResponse = Task.FromException<TimeRecord>(new AuthenticationRequiredException());

        await tested.EndRecordingAsync(CurrentSession, 調査);

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>以前のセッションで要求したプロジェクトの終了が再ログイン後に認証エラーになっても、新しいセッションを保ちます。</summary>
    /// <returns>以前の終了応答と再ログイン後のセッション状態の検証が完了するまでのタスク。</returns>
    [Fact]
    public async Task 以前のセッションでプロジェクトを指定した終了が後から認証エラーになっても新しいセッションを保ちます()
    {
        var 記録サービス = await Arrange調査の記録一覧を取得したセッション(記録中: true);
        var 応答 = 記録サービス.DelayEndResponse();

        var 前の終了 = tested.EndRecordingAsync(CurrentSession, 調査);
        記録サービス.EndRequests.Should().Equal(記録サービス.StartedRecord);
        tested.SignOut();
        await tested.SignInAsync(次のトークン);
        var 今のセッション = CurrentSession;

        応答.SetException(new AuthenticationRequiredException());
        await 前の終了;

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>未指定の記録が先頭にあっても、選択したプロジェクトの記録だけに終了を要求します。</summary>
    /// <returns>選択中の記録操作と終了要求の検証が完了するまでのタスク。</returns>
    [Fact]
    public async Task プロジェクトを選んで記録を操作すると選んだプロジェクトの記録だけに終了を要求します()
    {
        var 調査の記録 = TimeRecord.Start(進行中の記録.StartedAt, 調査);
        var 記録サービス = await Arrange記録一覧を取得したセッション([進行中の記録, 調査の記録], 調査の記録);
        CurrentSession.ProjectTabs.SelectProject(調査);

        await tested.ToggleSelectedRecordingAsync(CurrentSession);

        記録サービス.EndRequests.Should().Equal(調査の記録);
        記録サービス.StartProjectRequests.Should().BeEmpty();
    }

    /// <summary>プロジェクトを選択せず待機中に操作すると、所属を指定せず記録の開始を要求します。</summary>
    /// <returns>未指定での記録操作と開始要求の検証が完了するまでのタスク。</returns>
    [Fact]
    public async Task プロジェクト未指定で待機中に記録を操作すると所属を指定せずに開始を要求します()
    {
        var 記録サービス = await Arrange記録一覧を取得したセッション([], 進行中の記録);

        await tested.ToggleSelectedRecordingAsync(CurrentSession);

        記録サービス.StartProjectRequests.Should().ContainSingle().Which.Should().BeNull();
        記録サービス.EndRequests.Should().BeEmpty();
    }

    /// <summary>プロジェクト登録が認証切れになると現在のセッションを閉じ、再ログインを案内することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 現在のセッションの登録で認証切れになるとセッションを閉じ再ログインを案内します()
    {
        await Arrange登録に失敗するセッション(new AuthenticationRequiredException());

        await tested.RegisterProjectAsync(CurrentSession);

        tested.Session.Should().BeNull();
        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>通常の登録失敗ではセッションを保持し、登録失敗状態となるが再認証は要求しないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 通常の登録失敗ではセッションを保ち登録の失敗状態にします()
    {
        await Arrange登録に失敗するセッション(new InvalidOperationException());

        (await tested.RegisterProjectAsync(CurrentSession)).Should().BeFalse();

        CurrentSession.ProjectTabs.Registration.IsRegistrationFailed.Should().BeTrue();
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>前のセッションの登録が認証切れになっても今のセッションを閉じません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 以前の登録が後から認証エラーになっても新しいセッションを保ちます()
    {
        var 応答 = ArrangeFor以前の登録が後から認証エラーになっても新しいセッションを保ちます();

        await tested.SignInAsync(最初のトークン);
        var 前の登録 = tested.RegisterProjectAsync(CurrentSession);
        tested.SignOut();
        await tested.SignInAsync(次のトークン);
        var 今のセッション = CurrentSession;

        応答.SetException(new AuthenticationRequiredException());
        await 前の登録;

        CurrentSession.Should().BeSameAs(今のセッション);
        tested.IsAuthenticationRequired.Should().BeFalse();
    }

    /// <summary>先のログインの登録応答だけを保留し、後のログインには通常のサービスを返します。</summary>
    /// <returns>先のログインの登録要求に返す応答を、後から成功または失敗で完了できる完了源。</returns>
    TaskCompletionSource<Project> ArrangeFor以前の登録が後から認証エラーになっても新しいセッションを保ちます()
    {
        var response = new TaskCompletionSource<Project>(TaskCreationOptions.RunContinuationsAsynchronously);
        createProjects = token => token == 最初のトークン ? Arrange登録応答のあるサービス(response.Task) : ProjectGatewayMocks.Create();
        return response;
    }

    /// <summary>指定された応答でプロジェクト登録要求を受け付けるテスト用サービスを用意します。</summary>
    /// <param name="response">登録要求へ返すタスク。未完了なら登録応答を保留できます。</param>
    /// <returns>指定の登録応答を返すプロジェクトサービス。</returns>
    static IProjectGateway Arrange登録応答のあるサービス(Task<Project> response)
    {
        var gateway = ProjectGatewayMocks.Create();
        gateway.RespondWithRegistration(response);
        return gateway;
    }

    /// <summary>登録要求だけが指定した失敗となるサービスを用意します。</summary>
    /// <param name="error">登録要求に対して返す例外。</param>
    /// <returns>指定の例外で登録に失敗するプロジェクトサービス。</returns>
    static IProjectGateway Arrange登録に失敗するサービス(Exception error) =>
        Arrange登録応答のあるサービス(Task.FromException<Project>(error));

    /// <summary>通常の認証結果で最初のログインを済ませます。</summary>
    /// <returns>既定の認証結果に対応するセッションを利用できる時点で完了するタスク。</returns>
    Task Arrangeログイン済みのセッション() => tested.SignInAsync(最初のトークン);

    /// <summary>先のセッションに指定した下書きを入力した登録フォームを用意し、そのタブ状態を返します。</summary>
    /// <param name="projectName">最初のセッションで登録フォームに入力するプロジェクト名。</param>
    /// <returns>ログイン後、指定した名前を下書きに入力した登録フォームを持つタブの ViewModel を返すタスク。</returns>
    async Task<ProjectTabsViewModel> Arrangeログイン後の登録フォーム(string projectName)
    {
        await Arrangeログイン済みのセッション();
        var tabs = CurrentSession.ProjectTabs;
        tabs.Registration.Open();
        tabs.Registration.ProjectName = projectName;
        return tabs;
    }

    /// <summary>一覧取得要求に指定された失敗を返すサービスを準備します。</summary>
    /// <param name="error">プロジェクト一覧取得に対して返す例外。</param>
    void Arrange一覧取得の失敗(Exception error) =>
        createProjects = _ => ProjectGatewayMocks.CreateWithListResponse(Task.FromException<ImmutableArray<Project>>(error));

    /// <summary>全ての認証結果に同じプロジェクトサービスを割り当て、一覧応答を保留して要求回数を確認できるようにします。</summary>
    /// <returns>保留したプロジェクト一覧の応答を完了できる完了源と、一覧要求の回数を検査するためのサービス。</returns>
    (TaskCompletionSource<ImmutableArray<Project>> Response, IProjectGateway Gateway)
        Arrange一覧応答の保留()
    {
        var response = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = ProjectGatewayMocks.CreateWithListResponse(response.Task);
        createProjects = _ => gateway;
        return (response, gateway);
    }

    /// <summary>同じセッションで初回一覧の取得とプロジェクトの登録を開始し、どちらも応答待ちにします。</summary>
    /// <returns>一覧取得と登録の各操作の完了を待つタスクと、それぞれの応答を独立して返せる完了源。</returns>
    (
        Task 一覧取得,
        TaskCompletionSource<ImmutableArray<Project>> 一覧応答,
        Task 登録,
        TaskCompletionSource<Project> 登録応答)
        Arrange一覧取得と登録の応答待ち()
    {
        var (一覧応答, gateway) = Arrange一覧応答の保留();
        var 登録応答 = new TaskCompletionSource<Project>(TaskCreationOptions.RunContinuationsAsynchronously);
        gateway.RespondWithRegistration(登録応答.Task);

        var 一覧取得 = tested.SignInAsync(最初のトークン);
        var フォーム = CurrentSession.ProjectTabs.Registration;
        フォーム.Open();
        フォーム.ProjectName = 開発.Name;
        var 登録 = tested.RegisterProjectAsync(CurrentSession);
        gateway.ShouldHaveReceivedRegistrationRequest(開発.Name, Times.Once());
        return (一覧取得, 一覧応答, 登録, 登録応答);
    }

    /// <summary>前のセッションの一覧応答を保留し、次の一覧は既定の空一覧か指定した一覧にします。</summary>
    /// <param name="nextProjects">再ログイン後の一覧として返すプロジェクト群。指定しない場合は既定の空一覧を返します。</param>
    /// <returns>最初のセッションの一覧応答を後から完了させるための完了源。</returns>
    TaskCompletionSource<ImmutableArray<Project>> Arrange前の一覧応答の保留(ImmutableArray<Project> nextProjects = default)
    {
        var response = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        createProjects =
            token =>
                token == 最初のトークン
                    ? ProjectGatewayMocks.CreateWithListResponse(response.Task)
                : nextProjects.IsDefault
                    ? ProjectGatewayMocks.Create()
                : ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(nextProjects));
        return response;
    }

    /// <summary>調査プロジェクトを利用できる最初のセッションで記録一覧を読み込みます。</summary>
    /// <param name="記録中">調査に進行中の記録を一件用意する場合はtrue、待機中にする場合はfalse。</param>
    /// <returns>一覧取得後に開始要求を確認し、終了応答を設定できる最初のセッションの記録サービス。</returns>
    Task<StubTimeRecordGateway> Arrange調査の記録一覧を取得したセッション(bool 記録中)
    {
        var 記録 = TimeRecord.Start(進行中の記録.StartedAt, 調査);
        return Arrange記録一覧を取得したセッション(記録中 ? [記録] : [], 記録);
    }

    /// <summary>調査タブのあるセッションで指定した一覧を読み込み、記録操作の要求を観測できるようにします。</summary>
    /// <param name="records">最初のセッションで読み込む記録一覧。</param>
    /// <param name="record">開始時に返す記録。終了時にはこの記録に終了時刻を付けて返します。</param>
    /// <returns>一覧取得後に開始・終了の要求と応答を扱える最初のセッションの記録サービス。</returns>
    async Task<StubTimeRecordGateway> Arrange記録一覧を取得したセッション(ImmutableArray<TimeRecord> records, TimeRecord record)
    {
        var 記録サービス = new StubTimeRecordGateway(record, record.End(record.StartedAt.AddMinutes(30))) { Records = records };

        createTimeRecords = token => token == 最初のトークン ? 記録サービス : Mock.Of<ITimeRecordGateway>();
        createProjects = _ => ProjectGatewayMocks.CreateWithListResponse(Task.FromResult<ImmutableArray<Project>>([調査]));
        await Arrangeログイン済みのセッション();
        await tested.LoadRecordsAsync(CurrentSession);
        return 記録サービス;
    }

    /// <summary>登録要求に指定された失敗を返すセッションを用意します。</summary>
    /// <param name="error">現在のセッションのプロジェクト登録で通知する例外。</param>
    /// <returns>ログイン済みで、登録要求が指定の例外で失敗する状態になった時点で完了するタスク。</returns>
    async Task Arrange登録に失敗するセッション(Exception error)
    {
        createProjects = _ => Arrange登録に失敗するサービス(error);
        await Arrangeログイン済みのセッション();
    }
}
