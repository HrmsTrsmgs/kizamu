using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Moq;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

/// <summary>登録ダイアログの開閉と下書き、二重送信の抑止、登録結果の通知を検証します。</summary>
public sealed class ProjectRegistrationViewModelTests
{
    /// <summary>登録成功時に一覧へ渡されたプロジェクトを保持し、失敗時に追加されないことも確認します。</summary>
    readonly List<Project> 登録されたプロジェクト = [];

    /// <summary>登録成功後に返される通常のプロジェクトです。</summary>
    readonly Project プロジェクトA = new("プロジェクトA");

    /// <summary>入力した名前とは異なる名前でサーバーから返される登録結果です。</summary>
    readonly Project 登録済み = new("登録済み");

    /// <summary>登録応答をケースごとに指定するサービスです。</summary>
    readonly IProjectGateway gateway = new Mock<IProjectGateway>().Object;
    /// <summary>登録条件と登録先への通知を観測する検証対象です。</summary>
    readonly ProjectRegistrationViewModel tested;

    /// <summary>登録の応答をケースごとに設定するダイアログを用意します。</summary>
    public ProjectRegistrationViewModelTests() => tested = new(gateway, 登録されたプロジェクト.Add);

    /// <summary>サーバーが登録したプロジェクトを登録先へ渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task サーバーが登録したプロジェクトを登録先へ渡します()
    {
        ArrangeForサーバーが登録したプロジェクトを登録先へ渡します("プロジェクトA", 登録済み);

        await tested.RegisterAsync();

        登録されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(登録済み);
    }

    /// <summary>指定の名前が入力済みで、その名前の登録に対して指定の確定結果が返る状態を用意します。</summary>
    /// <param name="name">登録フォームの下書きおよびサービスへ渡す登録要求の名前。</param>
    /// <param name="registered">サーバーから返す確定済みのプロジェクト。</param>
    void ArrangeForサーバーが登録したプロジェクトを登録先へ渡します(string name, Project registered)
    {
        gateway.RespondWithRegistration(name, registered);
        tested.ProjectName = name;
    }

    /// <summary>プロジェクトの追加を始めると名前を入力するダイアログが開きます。</summary>
    [Fact]
    public void プロジェクトの追加を始めると名前を入力するダイアログが開きます()
    {
        tested.Open();

        tested.IsOpen.Should().BeTrue();
    }

    /// <summary>入力済みのフォームから登録またはキャンセルした際の、下書き・一覧・ダイアログの状態を検証します。</summary>
    public sealed class 名前入力済みのダイアログTests
    {
        /// <summary>登録成功時に一覧へ渡されたプロジェクトを保持し、失敗時に追加されないことも確認します。</summary>
        readonly List<Project> 登録されたプロジェクト = [];
        /// <summary>名前を入力したダイアログの下書きと登録先への通知を確認する対象です。</summary>
        readonly ProjectRegistrationViewModel tested;

        /// <summary>普通の名前を入力済みで、登録結果が保持されるダイアログを用意します。</summary>
        public 名前入力済みのダイアログTests()
        {
            tested = Arrange名前入力済みのダイアログ(ProjectGatewayMocks.Create(), 登録されたプロジェクト.Add);
        }

        /// <summary>ダイアログを閉じた登録の結果を返します。</summary>
        [Fact]
        public async Task 登録成功でダイアログを閉じるとtrueを返します()
        {
            (await tested.RegisterAsync()).Should().BeTrue();
        }

        /// <summary>プロジェクトの追加をキャンセルすると追加ダイアログが閉じます。</summary>
        [Fact]
        public void プロジェクトの追加をキャンセルすると追加ダイアログが閉じます()
        {
            tested.Cancel();

            tested.IsOpen.Should().BeFalse();
        }

        /// <summary>プロジェクトの追加をキャンセルして開き直すと名前の入力欄は空です。</summary>
        [Fact]
        public void プロジェクトの追加をキャンセルして開き直すと名前の入力欄は空です()
        {
            tested.Cancel();
            tested.Open();

            tested.ProjectName.Should().BeEmpty();
        }

        /// <summary>プロジェクトの追加をキャンセルすると登録先へプロジェクトは渡されません。</summary>
        [Fact]
        public void プロジェクトの追加をキャンセルすると登録先へプロジェクトは渡されません()
        {
            tested.Cancel();

            登録されたプロジェクト.Should().BeEmpty();
        }

        /// <summary>プロジェクトを登録すると入力した名前のプロジェクトを登録先へ渡します。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task プロジェクトを登録すると入力した名前のプロジェクトを登録先へ渡します()
        {
            await tested.RegisterAsync();

            登録されたプロジェクト.Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
        }

        /// <summary>追加ダイアログでプロジェクトを登録するとダイアログが閉じます。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task 追加ダイアログでプロジェクトを登録するとダイアログが閉じます()
        {
            await tested.RegisterAsync();

            tested.IsOpen.Should().BeFalse();
        }

        /// <summary>プロジェクトの登録後に追加ダイアログを開き直すと名前の入力欄は空です。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task プロジェクトの登録後に追加ダイアログを開き直すと名前の入力欄は空です()
        {
            await tested.RegisterAsync();

            tested.Open();

            tested.ProjectName.Should().BeEmpty();
        }
    }

    /// <summary>通常の登録失敗後に保つダイアログの状態と一覧を検証します。</summary>
    public sealed class 登録に失敗するダイアログTests
    {
        /// <summary>登録失敗後にプロジェクトが追加されなかったことを照合する登録先です。</summary>
        readonly List<Project> 登録されたプロジェクト = [];
        /// <summary>通常の登録失敗を返す入力済みのダイアログです。</summary>
        readonly ProjectRegistrationViewModel tested;

        /// <summary>名前を入力済みで、登録に失敗するダイアログを用意します。</summary>
        public 登録に失敗するダイアログTests()
        {
            tested = Arrange登録に失敗する名前入力済みのダイアログ(new InvalidOperationException(), 登録されたプロジェクト.Add);
        }

        /// <summary>通常の登録失敗の結果を返します。</summary>
        [Fact]
        public async Task 登録に失敗するとfalseを返します()
        {
            (await tested.RegisterAsync()).Should().BeFalse();
        }

        /// <summary>登録に失敗すると入力した名前を保持します。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task 登録に失敗すると入力した名前を保持します()
        {
            await tested.RegisterAsync();

            tested.ProjectName.Should().Be("プロジェクトA");
        }

        /// <summary>登録に失敗すると追加ダイアログが開いたままになります。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task 登録に失敗すると追加ダイアログが開いたままになります()
        {
            await tested.RegisterAsync();

            tested.IsOpen.Should().BeTrue();
        }

        /// <summary>登録に失敗すると登録先へプロジェクトを渡しません。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task 登録に失敗すると登録先へプロジェクトを渡しません()
        {
            await tested.RegisterAsync();

            登録されたプロジェクト.Should().BeEmpty();
        }

        /// <summary>登録に失敗すると失敗状態になります。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task 登録に失敗すると失敗状態になります()
        {
            await tested.RegisterAsync();

            tested.IsRegistrationFailed.Should().BeTrue();
        }
    }

    /// <summary>認証が切れた登録要求の結果の種類を検証します。</summary>
    public sealed class 認証切れのダイアログTests
    {
        /// <summary>認証切れの失敗を返す入力済みのダイアログです。</summary>
        readonly ProjectRegistrationViewModel tested;

        /// <summary>名前を入力済みで、登録時に認証切れになるダイアログを用意します。</summary>
        public 認証切れのダイアログTests()
        {
            tested = Arrange登録に失敗する名前入力済みのダイアログ(new AuthenticationRequiredException(), _ => { });
        }

        /// <summary>認証切れ時の登録結果を返します。</summary>
        [Fact]
        public async Task 登録時に認証切れになるとfalseを返します()
        {
            (await tested.RegisterAsync()).Should().BeFalse();
        }

        /// <summary>登録時に認証を確認できないと再認証が必要になります。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task 登録時に認証を確認できないと再認証が必要になります()
        {
            await tested.RegisterAsync();

            tested.IsAuthenticationRequired.Should().BeTrue();
        }

        /// <summary>認証切れは通常の登録失敗として扱いません。</summary>
        /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
        [Fact]
        public async Task 認証切れは通常の登録失敗として扱いません()
        {
            await tested.RegisterAsync();

            tested.IsRegistrationFailed.Should().BeFalse();
        }
    }

    /// <summary>キャンセル前の登録が成功した場合も、新しい下書きと開いた状態を保ち、登録結果を一覧へ渡します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 先の登録が成功しても開き直した追加ダイアログと下書きを保持します()
    {
        var 応答 = Arrange登録の応答を保留();
        const string 新しい下書き = "プロジェクトB";

        tested.Open();
        tested.ProjectName = プロジェクトA.Name;
        var 最初の登録 = tested.RegisterAsync();
        tested.Cancel();
        tested.Open();
        tested.ProjectName = 新しい下書き;
        応答.SetResult(プロジェクトA);
        await 最初の登録;

        登録されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(プロジェクトA);
        tested.IsOpen.Should().BeTrue();
        tested.ProjectName.Should().Be(新しい下書き);
    }

    /// <summary>キャンセル前の登録が通常の失敗で終わった場合、開き直したダイアログには失敗を表示しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 先の登録が失敗しても開き直した追加ダイアログに失敗を表示しません()
    {
        var 応答 = Arrange登録の応答を保留();

        tested.Open();
        var 最初の登録 = tested.RegisterAsync();
        tested.Cancel();
        tested.Open();
        応答.SetException(new InvalidOperationException());
        await 最初の登録;

        tested.IsRegistrationFailed.Should().BeFalse();
    }

    /// <summary>キャンセル前の登録が通常の失敗で終わっても、開き直したダイアログで新しい名前の入力を続けられます。</summary>
    /// <returns>先の登録が失敗し、ダイアログの開閉状態と下書きの検証が完了するまでのタスク。</returns>
    [Fact]
    public async Task 先の登録が失敗しても開き直した追加ダイアログと下書きを保持します()
    {
        var 応答 = Arrange登録の応答を保留();
        const string 新しい下書き = "プロジェクトB";

        tested.Open();
        tested.ProjectName = プロジェクトA.Name;
        var 最初の登録 = tested.RegisterAsync();
        tested.Cancel();
        tested.Open();
        tested.ProjectName = 新しい下書き;
        応答.SetException(new InvalidOperationException());
        await 最初の登録;

        tested.IsOpen.Should().BeTrue();
        tested.ProjectName.Should().Be(新しい下書き);
    }

    /// <summary>キャンセル前の登録が認証切れになった場合は、開き直した後も再認証が必要になります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 先の登録が認証切れになると開き直した後も再認証が必要になります()
    {
        var 応答 = Arrange登録の応答を保留();

        tested.Open();
        var 最初の登録 = tested.RegisterAsync();
        tested.Cancel();
        tested.Open();
        応答.SetException(new AuthenticationRequiredException());
        await 最初の登録;

        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>キャンセル後の旧登録の結果を返します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task キャンセル後に先の登録が成功するとfalseを返します()
    {
        var 応答 = Arrange登録の応答を保留();
        tested.Open();
        var 登録 = tested.RegisterAsync();
        tested.Cancel();
        tested.Open();
        応答.SetResult(プロジェクトA);
        (await 登録).Should().BeFalse();
    }

    /// <summary>応答待ちの重複操作の結果を返します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 登録応答待ちの重複操作はfalseを返します()
    {
        Arrange登録の応答を保留();
        var 最初の登録 = tested.RegisterAsync();

        await tested.Awaiting(it => it.RegisterAsync()).Should().CompleteWithinAsync(TimeSpan.FromSeconds(1)).WithResult(false);
    }

    /// <summary>登録の応答を待っている間は重ねて登録しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 登録の応答を待っている間は重ねて登録しません()
    {
        var 応答 = Arrange登録の応答を保留();

        var 最初の登録 = tested.RegisterAsync();
        var 二度目の登録 = tested.RegisterAsync();
        応答.SetResult(プロジェクトA);
        await Task.WhenAll(最初の登録, 二度目の登録);

        gateway.ShouldHaveReceivedRegistrationRequest("", Times.Once());
    }

    /// <summary>登録の失敗後は再度登録できます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 登録の失敗後は再度登録できます()
    {
        await ArrangeFor登録の失敗後は再度登録できます();

        await tested.RegisterAsync();

        登録されたプロジェクト.Should().ContainSingle();
        gateway.ShouldHaveReceivedRegistrationRequest("", Times.Exactly(2));
    }

    /// <summary>最初の登録には失敗済みで、再試行時に通常のプロジェクトが返る状態を用意します。</summary>
    /// <returns>初回の登録が失敗し、再試行できる時点で完了するタスク。</returns>
    async Task ArrangeFor登録の失敗後は再度登録できます()
    {
        gateway.RespondAfterRegistrationFailure(new InvalidOperationException(), プロジェクトA);
        await tested.RegisterAsync();
    }

    /// <summary>登録で指定した失敗を返す、名前入力済みのフォームを用意します。</summary>
    /// <param name="error">名前入力済みのフォームに対する登録操作で返す例外。</param>
    /// <param name="addProject">登録に成功したプロジェクトを登録先へ通知する処理。</param>
    /// <returns>名前入力済みで、指定の例外により登録が失敗するフォームの ViewModel。</returns>
    static ProjectRegistrationViewModel Arrange登録に失敗する名前入力済みのダイアログ(
        Exception error, Action<Project> addProject)
    {
        var gateway = new Mock<IProjectGateway>().Object;
        gateway.FailRegistration(error);
        return Arrange名前入力済みのダイアログ(gateway, addProject);
    }

    /// <summary>開いた状態でプロジェクト名が入力済みのフォームを用意します。</summary>
    /// <param name="gateway">フォームから登録を要求するテスト用のプロジェクトサービス。</param>
    /// <param name="addProject">登録成功後にプロジェクトを登録先へ通知する処理。</param>
    /// <returns>指定のサービスと登録先を使い、開いた状態で名前を入力済みのフォームの ViewModel。</returns>
    static ProjectRegistrationViewModel Arrange名前入力済みのダイアログ(IProjectGateway gateway, Action<Project> addProject)
    {
        var registration = new ProjectRegistrationViewModel(gateway, addProject);
        registration.Open();
        registration.ProjectName = "プロジェクトA";
        return registration;
    }

    /// <summary>プロジェクト登録の応答を保留し、後から確定したプロジェクトを返せるようにします。</summary>
    /// <returns>プロジェクトの登録応答を後から完了させるための完了源。</returns>
    TaskCompletionSource<Project> Arrange登録の応答を保留()
    {
        var response = new TaskCompletionSource<Project>();
        gateway.RespondWithRegistration(response.Task);
        return response;
    }
}
