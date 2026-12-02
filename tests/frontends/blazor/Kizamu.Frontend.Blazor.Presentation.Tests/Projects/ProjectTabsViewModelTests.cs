using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

/// <summary>一覧の読み込みと登録後の追加、タブ選択、取得要求が重なった場合の扱いを検証します。</summary>
public sealed class ProjectTabsViewModelTests
{
    /// <summary>テスト用のサービスで一覧、選択、登録済みプロジェクトの追加を操作するタブ状態です。</summary>
    readonly ProjectTabsViewModel tested = new(ProjectGatewayMocks.Create());

    /// <summary>サーバーから取得したプロジェクトが順序どおり一覧に反映されます。</summary>
    [Fact]
    public async Task サーバーから取得したプロジェクトが順序どおり一覧に反映されます()
    {
        var プロジェクト = new[] { new Project("プロジェクトA"), new Project("プロジェクトB") };
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.GetProjectsAsync()).ReturnsAsync([.. プロジェクト]);
        var tested = new ProjectTabsViewModel(gateway.Object);

        await tested.LoadAsync();

        tested.Projects.Should().Equal(プロジェクト);
    }

    /// <summary>プロジェクト一覧の応答待ちに再度取得を求めても要求は一度だけ送ります。</summary>
    [Fact]
    public async Task プロジェクト一覧の応答待ちに再度取得を求めても要求は一度だけ送ります()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = 一覧の応答を保留する(応答.Task);
        var tested = new ProjectTabsViewModel(gateway.Object);

        var 最初の取得 = tested.LoadAsync();
        var 重ねた取得 = tested.LoadAsync();
        応答.SetResult([new("開発")]);
        await Task.WhenAll(最初の取得, 重ねた取得);

        一覧要求の回数を確認する(gateway, Times.Once());
    }

    /// <summary>プロジェクトを選ぶとそのタブが選択され未指定タブを選ぶと選択対象は未指定に戻ります。</summary>
    [Fact]
    public void プロジェクトを選ぶとそのタブが選択され未指定タブを選ぶと選択対象は未指定に戻ります()
    {
        var プロジェクト = new Project("プロジェクトA");

        tested.SelectProject(プロジェクト);

        tested.SelectedProject.Should().BeSameAs(プロジェクト);

        tested.SelectProject(null);

        tested.SelectedProject.Should().BeNull();
    }

    /// <summary>登録ダイアログから確定したプロジェクトがタブの一覧に加わります。</summary>
    [Fact]
    public async Task 登録ダイアログから確定したプロジェクトがタブの一覧に加わります()
    {
        tested.Registration.ProjectName = "プロジェクトA";

        await tested.Registration.RegisterAsync();

        tested.Projects.Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
    }

    /// <summary>通信で一覧を取得できない場合は一覧未確認の状態になります。</summary>
    [Fact]
    public async Task 一覧を通信で取得できなかった場合は一覧未確認の状態になります()
    {
        var gateway = 一覧の応答を保留する(
            Task.FromException<ImmutableArray<Project>>(new ProjectListUnavailableException(new InvalidOperationException())));
        var tested = new ProjectTabsViewModel(gateway.Object);

        await tested.LoadAsync();

        tested.IsListUnconfirmed.Should().BeTrue();
    }

    /// <summary>失敗後に一覧の取得が成功すると未確認の状態を解除します。</summary>
    [Fact]
    public async Task 一覧の取得に再挑戦して成功すると未確認の状態を解除します()
    {
        var gateway = 一覧の応答を保留する(
            Task.FromException<ImmutableArray<Project>>(new ProjectListUnavailableException(new InvalidOperationException())));
        var tested = new ProjectTabsViewModel(gateway.Object);
        await tested.LoadAsync();
        一覧の応答を設定する(gateway, Task.FromResult<ImmutableArray<Project>>([new("開発")]));

        await tested.LoadAsync();

        tested.IsListUnconfirmed.Should().BeFalse();
        tested.Projects.Should().ContainSingle().Which.Name.Should().Be("開発");
    }

    /// <summary>一覧の通信失敗を待つ重複要求も一度の通信で同じ結果を受け取ります。</summary>
    [Fact]
    public async Task 一覧の通信失敗を待つ重複要求は追加の通信を行いません()
    {
        var 応答 = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = 一覧の応答を保留する(応答.Task);
        var tested = new ProjectTabsViewModel(gateway.Object);
        var 最初の取得 = tested.LoadAsync();
        var 重ねた取得 = tested.LoadAsync();

        応答.SetException(new ProjectListUnavailableException(new InvalidOperationException()));
        await Task.WhenAll(最初の取得, 重ねた取得);

        重ねた取得.Should().BeSameAs(最初の取得);
        tested.IsListUnconfirmed.Should().BeTrue();
        一覧要求の回数を確認する(gateway, Times.Once());
    }

    /// <summary>認証切れは一覧の未確認状態に変換せず呼び出し元へ伝えます。</summary>
    [Fact]
    public async Task 一覧の認証切れは呼び出し元へ伝えます()
    {
        var gateway = 一覧の応答を保留する(
            Task.FromException<ImmutableArray<Project>>(new AuthenticationRequiredException()));
        var tested = new ProjectTabsViewModel(gateway.Object);

        var 操作 = () => tested.LoadAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
        tested.IsListUnconfirmed.Should().BeFalse();
    }

    /// <summary>一覧を取得できない場合でも分類対象外の例外は呼び出し元へ伝えます。</summary>
    [Fact]
    public async Task 一覧の分類対象外の例外は呼び出し元へ伝えます()
    {
        var error = new InvalidOperationException();
        var gateway = 一覧の応答を保留する(Task.FromException<ImmutableArray<Project>>(error));
        var tested = new ProjectTabsViewModel(gateway.Object);

        var 操作 = () => tested.LoadAsync();

        (await 操作.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(error);
        tested.IsListUnconfirmed.Should().BeFalse();
    }

    /// <summary>一覧取得の完了をテストから制御し、応答待ちや遅れて届いた結果を再現します。</summary>
    static Mock<IProjectGateway> 一覧の応答を保留する(Task<ImmutableArray<Project>> response)
    {
        var gateway = new Mock<IProjectGateway>();
        一覧の応答を設定する(gateway, response);
        return gateway;
    }

    /// <summary>一覧取得要求に対する応答を設定します。</summary>
    static void 一覧の応答を設定する(Mock<IProjectGateway> gateway, Task<ImmutableArray<Project>> response) =>
        gateway.Setup(it => it.GetProjectsAsync()).Returns(response);

    /// <summary>応答待ちやログイン切り替えをまたいで、一覧取得の回数が期待どおりかを確認します。</summary>
    static void 一覧要求の回数を確認する(Mock<IProjectGateway> gateway, Times times) =>
        gateway.Verify(it => it.GetProjectsAsync(), times);
}
