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

    /// <summary>サーバーが登録したプロジェクトを登録先へ渡します。</summary>
    [Fact]
    public async Task サーバーが登録したプロジェクトを登録先へ渡します()
    {
        var 登録結果 = new Project("登録済み");
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.RegisterProjectAsync("プロジェクトA")).ReturnsAsync(登録結果);
        var registration = new ProjectRegistrationViewModel(gateway.Object, 登録されたプロジェクト.Add)
        {
            ProjectName = "プロジェクトA"
        };

        await registration.RegisterAsync();

        登録されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(登録結果);
    }

    /// <summary>プロジェクトの追加を始めると名前を入力するダイアログが開きます。</summary>
    [Fact]
    public void プロジェクトの追加を始めると名前を入力するダイアログが開きます()
    {
        var tested = new ProjectRegistrationViewModel(ProjectGatewayMocks.Create(), _ => { });

        tested.Open();

        tested.IsOpen.Should().BeTrue();
    }

    /// <summary>入力済みのフォームから登録またはキャンセルした際の、下書き・一覧・ダイアログの状態を検証します。</summary>
    public sealed class 名前入力済みのダイアログ
    {
        /// <summary>登録成功時に一覧へ渡されたプロジェクトを保持し、失敗時に追加されないことも確認します。</summary>
        readonly List<Project> 登録されたプロジェクト = [];
        /// <summary>名前を入力したダイアログの下書きと登録先への通知を確認する対象です。</summary>
        readonly ProjectRegistrationViewModel tested;

        /// <summary>登録先を用意してフォームを開き、プロジェクト名の下書きを入力します。</summary>
        public 名前入力済みのダイアログ()
        {
            tested = new(ProjectGatewayMocks.Create(), 登録されたプロジェクト.Add);
            tested.Open();
            tested.ProjectName = "プロジェクトA";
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
        [Fact]
        public async Task プロジェクトを登録すると入力した名前のプロジェクトを登録先へ渡します()
        {
            await tested.RegisterAsync();

            登録されたプロジェクト.Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
        }

        /// <summary>追加ダイアログでプロジェクトを登録するとダイアログが閉じます。</summary>
        [Fact]
        public async Task 追加ダイアログでプロジェクトを登録するとダイアログが閉じます()
        {
            await tested.RegisterAsync();

            tested.IsOpen.Should().BeFalse();
        }

        /// <summary>プロジェクトの登録後に追加ダイアログを開き直すと名前の入力欄は空です。</summary>
        [Fact]
        public async Task プロジェクトの登録後に追加ダイアログを開き直すと名前の入力欄は空です()
        {
            await tested.RegisterAsync();

            tested.Open();

            tested.ProjectName.Should().BeEmpty();
        }
    }

    /// <summary>登録に失敗すると入力した名前を保持します。</summary>
    [Fact]
    public async Task 登録に失敗すると入力した名前を保持します()
    {
        var registration = 登録に失敗する追加ダイアログを開く();

        await registration.RegisterAsync();

        registration.ProjectName.Should().Be("プロジェクトA");
    }

    /// <summary>登録に失敗すると追加ダイアログが開いたままになります。</summary>
    [Fact]
    public async Task 登録に失敗すると追加ダイアログが開いたままになります()
    {
        var registration = 登録に失敗する追加ダイアログを開く();

        await registration.RegisterAsync();

        registration.IsOpen.Should().BeTrue();
    }

    /// <summary>登録に失敗すると登録先へプロジェクトを渡しません。</summary>
    [Fact]
    public async Task 登録に失敗すると登録先へプロジェクトを渡しません()
    {
        var registration = 登録に失敗する追加ダイアログを開く();

        await registration.RegisterAsync();

        登録されたプロジェクト.Should().BeEmpty();
    }

    /// <summary>登録に失敗すると失敗状態になります。</summary>
    [Fact]
    public async Task 登録に失敗すると失敗状態になります()
    {
        var registration = 登録に失敗する追加ダイアログを開く();

        await registration.RegisterAsync();

        registration.IsRegistrationFailed.Should().BeTrue();
    }

    /// <summary>登録時に認証を確認できないと再認証が必要になります。</summary>
    [Fact]
    public async Task 登録時に認証を確認できないと再認証が必要になります()
    {
        var registration = 登録に失敗する追加ダイアログを開く(new AuthenticationRequiredException());

        await registration.RegisterAsync();

        registration.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>認証切れは通常の登録失敗として扱いません。</summary>
    [Fact]
    public async Task 認証切れは通常の登録失敗として扱いません()
    {
        var registration = 登録に失敗する追加ダイアログを開く(new AuthenticationRequiredException());

        await registration.RegisterAsync();

        registration.IsRegistrationFailed.Should().BeFalse();
    }

    /// <summary>登録の応答を待っている間は重ねて登録しません。</summary>
    [Fact]
    public async Task 登録の応答を待っている間は重ねて登録しません()
    {
        var 応答 = new TaskCompletionSource<Project>();
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).Returns(応答.Task);
        var registration = new ProjectRegistrationViewModel(gateway.Object, 登録されたプロジェクト.Add);

        var 最初の登録 = registration.RegisterAsync();
        var 二度目の登録 = registration.RegisterAsync();
        応答.SetResult(new Project("プロジェクトA"));
        await Task.WhenAll(最初の登録, 二度目の登録);

        gateway.Verify(it => it.RegisterProjectAsync(It.IsAny<string>()), Times.Once());
    }

    /// <summary>登録の失敗後は再度登録できます。</summary>
    [Fact]
    public async Task 登録の失敗後は再度登録できます()
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.SetupSequence(it => it.RegisterProjectAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException())
            .ReturnsAsync(new Project("プロジェクトA"));
        var registration = new ProjectRegistrationViewModel(gateway.Object, 登録されたプロジェクト.Add);
        await registration.RegisterAsync();

        await registration.RegisterAsync();

        登録されたプロジェクト.Should().ContainSingle();
    }

    /// <summary>指定した例外で登録が失敗するサービスを使うフォームを用意します。</summary>
    ProjectRegistrationViewModel 登録に失敗する追加ダイアログを開く(Exception? error = null)
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.RegisterProjectAsync(It.IsAny<string>())).ThrowsAsync(error ?? new InvalidOperationException());
        var registration = new ProjectRegistrationViewModel(gateway.Object, 登録されたプロジェクト.Add);
        registration.Open();
        registration.ProjectName = "プロジェクトA";
        return registration;
    }
}
