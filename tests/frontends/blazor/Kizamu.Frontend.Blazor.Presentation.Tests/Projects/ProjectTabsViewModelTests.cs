using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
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

        tested.Tabs.Should().Equal([null, .. プロジェクト]);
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

    /// <summary>登録したプロジェクトが未指定タブの後ろに登録順で並ぶことを確認します。</summary>
    [Fact]
    public async Task 登録したプロジェクトは未指定タブの後ろに登録順で並びます()
    {
        await 三件のプロジェクトを登録する();

        tested.Tabs.Select(it => it?.Name).Should().Equal(null, "プロジェクトA", "プロジェクトB", "プロジェクトC");
    }

    /// <summary>未指定タブだけがあるときは、そのタブの位置が左右どちらの移動先にもなります。</summary>
    [Fact]
    public void 未指定タブしかない場合は前後どちらの移動先も未指定タブです()
    {
        tested.Tabs.Should().ContainSingle().Which.Should().BeNull();

        tested.GetPreviousTabIndex(0).Should().Be(0);
        tested.GetNextTabIndex(0).Should().Be(0);
    }

    /// <summary>次の位置は押下元を起点にし、末尾からは先頭へ戻ります。</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 0)]
    public async Task 次のタブは表示順で一つ後で末尾の次は未指定タブです(int focusedIndex, int nextIndex)
    {
        await 三件のプロジェクトを登録する();

        tested.GetNextTabIndex(focusedIndex).Should().Be(nextIndex);
    }

    /// <summary>前の位置は押下元を起点にし、先頭からは末尾へ戻ります。</summary>
    [Theory]
    [InlineData(2, 1)]
    [InlineData(0, 3)]
    public async Task 前のタブは表示順で一つ前で未指定タブの前は末尾です(int focusedIndex, int previousIndex)
    {
        await 三件のプロジェクトを登録する();

        tested.GetPreviousTabIndex(focusedIndex).Should().Be(previousIndex);
    }

    /// <summary>未指定タブの後ろに、登録した三件のタブが並ぶ状態を用意します。</summary>
    async Task 三件のプロジェクトを登録する()
    {
        foreach (var name in new[] { "プロジェクトA", "プロジェクトB", "プロジェクトC" })
        {
            tested.Registration.ProjectName = name;
            await tested.Registration.RegisterAsync();
        }
    }

    /// <summary>初回一覧の応答待ちに登録が成功し、一覧にも同じIDのプロジェクトがあるとき、タブには一度だけ表示されます。</summary>
    [Fact]
    public async Task 初回一覧の応答待ちに登録したプロジェクトは同じIDの一覧項目が届いても一度だけ表示されます()
    {
        const string 登録済みID = "development";
        var 登録結果 = new Project("開発", 登録済みID);
        var 応答 = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = 一覧の応答を保留する(応答.Task);
        登録の応答を設定する(gateway, 登録結果);
        var tested = new ProjectTabsViewModel(gateway.Object);
        tested.Registration.ProjectName = 登録結果.Name;

        var 初回取得 = tested.LoadAsync();
        await tested.Registration.RegisterAsync();
        応答.SetResult([new(登録結果.Name, 登録済みID)]);
        await 初回取得;

        tested.Tabs.Should().ContainSingle(it => it != null && it.Id == 登録済みID);
    }

    /// <summary>初回一覧に表示済みのプロジェクトと同じIDが登録の応答で届いても、タブには一度だけ表示されます。</summary>
    [Fact]
    public async Task 初回一覧に表示されたプロジェクトは同じIDの登録応答が届いても一度だけ表示されます()
    {
        const string 登録済みID = "development";
        var 登録結果 = new Project("開発", 登録済みID);
        var 応答 = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gateway = 一覧の応答を保留する(応答.Task);
        登録の応答を設定する(gateway, 登録結果);
        var tested = new ProjectTabsViewModel(gateway.Object);

        var 初回取得 = tested.LoadAsync();
        応答.SetResult([new(登録結果.Name, 登録済みID)]);
        await 初回取得;
        tested.Registration.ProjectName = 登録結果.Name;
        await tested.Registration.RegisterAsync();

        tested.Tabs.Should().ContainSingle(it => it != null && it.Id == 登録済みID);
    }

    /// <summary>プロジェクトの登録が成功したときに返るプロジェクトを設定します。</summary>
    static void 登録の応答を設定する(Mock<IProjectGateway> gateway, Project project) =>
        gateway.Setup(it => it.RegisterProjectAsync(project.Name)).ReturnsAsync(project);

    /// <summary>一覧取得の完了をテストから制御し、応答待ちや遅れて届いた結果を再現します。</summary>
    static Mock<IProjectGateway> 一覧の応答を保留する(Task<ImmutableArray<Project>> response)
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.GetProjectsAsync()).Returns(response);
        return gateway;
    }

    /// <summary>応答待ちやログイン切り替えをまたいで、一覧取得の回数が期待どおりかを確認します。</summary>
    static void 一覧要求の回数を確認する(Mock<IProjectGateway> gateway, Times times) =>
        gateway.Verify(it => it.GetProjectsAsync(), times);
}
