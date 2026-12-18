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
    readonly ProjectTabsViewModel tested;
    /// <summary>各ケースで一覧応答を指定する同じプロジェクトサービスです。</summary>
    readonly IProjectGateway gateway = ProjectGatewayMocks.Create();

    /// <summary>一覧の取得やタブの選択で使う通常のプロジェクトです。</summary>
    readonly Project プロジェクトA = new("プロジェクトA");
    /// <summary>一覧に複数のプロジェクトがある場合の二件目です。</summary>
    readonly Project プロジェクトB = new("プロジェクトB");
    /// <summary>一件取得に成功した場合の通常のプロジェクトです。</summary>
    readonly Project 開発 = new("開発");

    /// <summary>未指定タブだけがあり、一覧応答と登録結果をテストから制御できるタブ状態を用意します。</summary>
    public ProjectTabsViewModelTests() => tested = new(gateway);

    /// <summary>サーバーから取得したプロジェクトが順序どおり一覧に反映されます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task サーバーから取得したプロジェクトが順序どおり一覧に反映されます()
    {
        Arrange一覧応答(プロジェクトA, プロジェクトB);

        await tested.LoadAsync();

        tested.Tabs.Should().Equal(null, プロジェクトA, プロジェクトB);
    }

    /// <summary>アーカイブ成功の通知を受けても、未指定と対象以外のプロジェクトを選択候補に残します。</summary>
    /// <returns>一覧の読み込みと通知後の候補の確認が終わるまでのタスク。</returns>
    [Fact(Skip = "06-アーカイブ-17 アーカイブ成功の反映は未実装です。対象だけを候補から外すRedで解除します。")]
    public async Task アーカイブ成功の通知を受けると対象のプロジェクトだけがタブの候補から外れます()
    {
        var 開発 = new Project("開発", "development");
        var 調査 = new Project("調査", "research");
        Arrange一覧応答(開発, 調査);
        await tested.LoadAsync();

        tested.ProjectArchived(調査);

        tested.Tabs.Should().Equal(null, 開発);
    }

    /// <summary>プロジェクト一覧の応答待ちに再度取得を求めても要求は一度だけ送ります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクト一覧の応答待ちに再度取得を求めても要求は一度だけ送ります()
    {
        var 応答 = Arrange一覧応答の保留();

        var 最初の取得 = tested.LoadAsync();
        var 重ねた取得 = tested.LoadAsync();
        応答.SetResult([開発]);
        await Task.WhenAll(最初の取得, 重ねた取得);

        gateway.ShouldHaveReceivedListRequest(Times.Once());
    }

    /// <summary>プロジェクトを選ぶとそのタブが選択され未指定タブを選ぶと選択対象は未指定に戻ります。</summary>
    [Fact]
    public void プロジェクトを選ぶとそのタブが選択され未指定タブを選ぶと選択対象は未指定に戻ります()
    {
        tested.SelectProject(プロジェクトA);

        tested.SelectedProject.Should().BeSameAs(プロジェクトA);

        tested.SelectProject(null);

        tested.SelectedProject.Should().BeNull();
    }

    /// <summary>登録したプロジェクトが未指定タブの後ろに登録順で並ぶことを確認します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 登録したプロジェクトは未指定タブの後ろに登録順で並びます()
    {
        await プロジェクトを登録する("プロジェクトA", "プロジェクトB", "プロジェクトC");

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
    /// <param name="focusedIndex">次のタブを探す起点となるゼロ始まりの表示位置。</param>
    /// <param name="nextIndex">起点の次に選ぶことを期待する表示位置。末尾からは 0。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 0)]
    public async Task 次のタブは表示順で一つ後で末尾の次は未指定タブです(int focusedIndex, int nextIndex)
    {
        await Arrange登録済みの三件のプロジェクト();

        tested.GetNextTabIndex(focusedIndex).Should().Be(nextIndex);
    }

    /// <summary>前の位置は押下元を起点にし、先頭からは末尾へ戻ります。</summary>
    /// <param name="focusedIndex">前のタブを探す起点となるゼロ始まりの表示位置。</param>
    /// <param name="previousIndex">起点の前に選ぶことを期待する表示位置。先頭からは末尾。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData(2, 1)]
    [InlineData(0, 3)]
    public async Task 前のタブは表示順で一つ前で未指定タブの前は末尾です(int focusedIndex, int previousIndex)
    {
        await Arrange登録済みの三件のプロジェクト();

        tested.GetPreviousTabIndex(focusedIndex).Should().Be(previousIndex);
    }

    /// <summary>初回一覧の応答待ちに登録が成功し、一覧にも同じIDのプロジェクトがあるとき、タブには一度だけ表示されます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回一覧の応答待ちに登録したプロジェクトは同じIDの一覧項目が届いても一度だけ表示されます()
    {
        const string 登録済みID = "development";
        var 登録結果 = new Project("開発", 登録済みID);
        var 応答 = Arrange一覧応答の保留と登録結果(登録結果);
        tested.Registration.ProjectName = 登録結果.Name;

        var 初回取得 = tested.LoadAsync();
        await tested.Registration.RegisterAsync();
        応答.SetResult([new(登録結果.Name, 登録済みID)]);
        await 初回取得;

        tested.Tabs.Should().ContainSingle(it => it != null && it.Id == 登録済みID);
    }

    /// <summary>初回一覧に表示済みのプロジェクトと同じIDが登録の応答で届いても、タブには一度だけ表示されます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 初回一覧に表示されたプロジェクトは同じIDの登録応答が届いても一度だけ表示されます()
    {
        const string 登録済みID = "development";
        var 登録結果 = new Project("開発", 登録済みID);
        var 応答 = Arrange一覧応答の保留と登録結果(登録結果);

        var 初回取得 = tested.LoadAsync();
        応答.SetResult([new(登録結果.Name, 登録済みID)]);
        await 初回取得;
        tested.Registration.ProjectName = 登録結果.Name;
        await tested.Registration.RegisterAsync();

        tested.Tabs.Should().ContainSingle(it => it != null && it.Id == 登録済みID);
    }

    /// <summary>通信で一覧を取得できない場合は一覧未確認の状態になります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧を通信で取得できなかった場合は一覧未確認の状態になります()
    {
        Arrange一覧取得の失敗(new ProjectListUnavailableException(new InvalidOperationException()));

        await tested.LoadAsync();

        tested.IsListUnconfirmed.Should().BeTrue();
    }

    /// <summary>失敗後に一覧の取得が成功すると未確認の状態を解除し、その一覧を反映することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧の取得に再挑戦して成功すると未確認の状態を解除し取得した一覧を反映します()
    {
        await ArrangeFor一覧の取得に再挑戦して成功すると未確認の状態を解除し取得した一覧を反映します();
        Arrange一覧応答(開発);

        await tested.LoadAsync();

        tested.IsListUnconfirmed.Should().BeFalse();
        tested.Tabs.Select(it => it?.Name).Should().Equal(null, "開発");
    }

    /// <summary>通常の通信失敗で一覧が未確認になった状態を用意します。</summary>
    /// <returns>通信失敗で一覧が未確認の状態になった時点で完了するタスク。</returns>
    async Task ArrangeFor一覧の取得に再挑戦して成功すると未確認の状態を解除し取得した一覧を反映します()
    {
        Arrange一覧取得の失敗(new ProjectListUnavailableException(new InvalidOperationException()));
        await tested.LoadAsync();
    }

    /// <summary>一覧取得の重複要求が同じ取得タスクを使い、一度の通信失敗で一覧が未確認になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧の通信失敗を待つ重複要求は同じ取得タスクを使い一度の通信で未確認になります()
    {
        var 応答 = Arrange一覧応答の保留();
        var 最初の取得 = tested.LoadAsync();
        var 重ねた取得 = tested.LoadAsync();

        応答.SetException(new ProjectListUnavailableException(new InvalidOperationException()));
        await Task.WhenAll(最初の取得, 重ねた取得);

        重ねた取得.Should().BeSameAs(最初の取得);
        tested.IsListUnconfirmed.Should().BeTrue();
        gateway.ShouldHaveReceivedListRequest(Times.Once());
    }

    /// <summary>認証切れは一覧の未確認状態に変換せず呼び出し元へ伝えます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧の認証切れは未確認にせず呼び出し元へ伝えます()
    {
        Arrange一覧取得の失敗(new AuthenticationRequiredException());

        var 操作 = () => tested.LoadAsync();

        await 操作.Should().ThrowAsync<AuthenticationRequiredException>();
        tested.IsListUnconfirmed.Should().BeFalse();
    }

    /// <summary>分類対象外の一覧取得失敗では一覧を未確認とせず、元の例外を呼び出し元へ伝えることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧の分類対象外の例外は未確認にせずそのまま呼び出し元へ伝えます()
    {
        var error = new InvalidOperationException();
        Arrange一覧取得の失敗(error);

        var 操作 = () => tested.LoadAsync();

        (await 操作.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(error);
        tested.IsListUnconfirmed.Should().BeFalse();
    }

    /// <summary>指定された名前の順にプロジェクトを登録します。</summary>
    /// <param name="names">登録フォームに入力し、指定の順序で登録を要求するプロジェクト名の配列。</param>
    /// <returns>すべての名前について順に登録を要求する処理が完了するタスク。</returns>
    async Task プロジェクトを登録する(params string[] names)
    {
        foreach (var name in names)
        {
            tested.Registration.ProjectName = name;
            await tested.Registration.RegisterAsync();
        }
    }

    /// <summary>未指定タブの後ろに、通常の三件のプロジェクトのタブが並ぶ状態を用意します。</summary>
    /// <returns>三件の通常プロジェクトの登録が完了するタスク。</returns>
    Task Arrange登録済みの三件のプロジェクト() =>
        プロジェクトを登録する(プロジェクトA.Name, プロジェクトB.Name, "プロジェクトC");

    /// <summary>指定した順序のプロジェクトを返す応答を用意します。</summary>
    /// <param name="projects">一覧取得で指定の表示順のまま返すプロジェクト群。</param>
    void Arrange一覧応答(params Project[] projects) =>
        gateway.RespondWithList(Task.FromResult<ImmutableArray<Project>>([.. projects]));

    /// <summary>プロジェクト一覧の応答をテストから後で完了できるようにします。</summary>
    /// <returns>プロジェクト一覧の応答を手動で成功または失敗にできる完了源。</returns>
    TaskCompletionSource<ImmutableArray<Project>> Arrange一覧応答の保留()
    {
        var response = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        gateway.RespondWithList(response.Task);
        return response;
    }

    /// <summary>一覧応答を後から完了できるようにし、指定したプロジェクトが登録の結果として返るようにします。</summary>
    /// <param name="project">指定名の登録要求に対して返す確定済みのプロジェクト。</param>
    /// <returns>初回のプロジェクト一覧応答を、登録要求とは独立に完了させるための完了源。</returns>
    TaskCompletionSource<ImmutableArray<Project>> Arrange一覧応答の保留と登録結果(Project project)
    {
        var response = Arrange一覧応答の保留();
        gateway.RespondWithRegistration(project.Name, project);
        return response;
    }

    /// <summary>一覧の取得要求が指定の例外を返すようにします。</summary>
    /// <param name="error">プロジェクト一覧取得に対して返す例外。</param>
    void Arrange一覧取得の失敗(Exception error) =>
        gateway.RespondWithList(Task.FromException<ImmutableArray<Project>>(error));
}
