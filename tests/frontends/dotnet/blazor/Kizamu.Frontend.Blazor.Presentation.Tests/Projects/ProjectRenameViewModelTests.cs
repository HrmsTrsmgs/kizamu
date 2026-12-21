using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Moq;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>名前変更の対象、入力状態、保存要求を検証します。</summary>
public sealed class ProjectRenameViewModelTests
{
    /// <summary>名前変更の成功応答を返し、変更要求を観測するサービスです。</summary>
    readonly IProjectGateway gateway = Arrange名前変更が成功するサービス();

    /// <summary>名前変更の対象、入力、保存を操作する検証対象です。</summary>
    readonly ProjectRenameViewModel tested;

    /// <summary>名前変更の対象を選ぶ前のViewModelを用意します。</summary>
    public ProjectRenameViewModelTests() => tested = new(gateway);

    /// <summary>変更を保存せずに切り替えるたびに、名前変更の対象と入力欄が選んだプロジェクトとその現在名になります。</summary>
    [Fact]
    public void 名前変更の対象を切り替えると選択対象と入力欄が切り替わり未保存の入力は戻りません()
    {
        var 開発 = new Project("開発", "development");
        var 調査 = new Project("調査", "research");

        tested.Open(開発);
        tested.ProjectName = "製品開発";
        tested.ProjectName.Should().Be("製品開発");

        tested.Open(調査);

        tested.ProjectName.Should().Be("調査");
        tested.TargetProject.Should().BeSameAs(調査);

        tested.Open(開発);

        tested.ProjectName.Should().Be("開発");
        tested.TargetProject.Should().BeSameAs(開発);
    }

    /// <summary>作成直後の名前変更対象は未選択を表すnullです。</summary>
    [Fact(Skip = "06-状態-01 切替テストでは初期の未選択状態を確認していません。初期状態の公開契約を独立して確認する工程で解除します。")]
    public void 作成直後は名前変更の対象が未選択です()
    {
        tested.TargetProject.Should().BeNull();
    }

    /// <summary>未保存の入力から名前変更の対象を切り替えた後、選択中のプロジェクトとその新しい入力による変更を一度だけ要求します。</summary>
    /// <returns>保存操作と名前変更要求の確認が完了するまでのタスク。</returns>
    [Fact]
    public async Task 名前変更の対象を切り替えて保存すると切り替え先と新しく入力した名前で一度だけ変更を要求します()
    {
        var 開発 = new Project("開発", "development");
        var 調査 = new Project("調査", "research");

        tested.Open(開発);
        tested.ProjectName = "製品開発";
        tested.Open(調査);
        tested.ProjectName = "市場調査";

        await tested.RenameAsync();

        ShouldHaveReceivedRenameRequest(調査, "市場調査", Times.Once());
    }

    /// <summary>名前変更のタスクはサービスの応答を待ち、サービスが名前変更を完了すると完了します。</summary>
    /// <returns>名前変更要求の応答前後のタスクの状態を確認するまでのタスク。</returns>
    [Fact(Skip = "06-状態-02 保存要求テストではサービスの応答完了まで待つことを確認していません。名前変更要求の完了を待つ公開契約を独立して確認する工程で解除します。")]
    public async Task 名前変更の操作はサービスの要求完了を待ちます()
    {
        var 応答 = ArrangeFor名前変更の操作はサービスの要求完了を待ちます();

        var 保存 = tested.RenameAsync();

        保存.IsCompleted.Should().BeFalse();

        応答.SetResult();
        await 保存.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken);
    }

    /// <summary>プロジェクトを選択し、名前変更の応答が完了する時点をテストから制御できる状態を用意します。</summary>
    /// <returns>サービスの名前変更要求の完了を通知する完了源。</returns>
    TaskCompletionSource ArrangeFor名前変更の操作はサービスの要求完了を待ちます()
    {
        var response = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock.Get(gateway).Setup(it => it.RenameProjectAsync(It.IsAny<Project>(), It.IsAny<string>())).Returns(response.Task);
        tested.Open(new("開発", "development"));
        return response;
    }

    /// <summary>指定されたプロジェクトと名前による変更要求が期待回数だけ送られ、他の名前変更要求が送られていないことを確認します。</summary>
    /// <param name="project">名前変更を要求する対象のプロジェクト。</param>
    /// <param name="name">変更を要求する新しい名前。</param>
    /// <param name="times">指定の名前変更要求と名前変更要求全体に期待する回数。</param>
    void ShouldHaveReceivedRenameRequest(Project project, string name, Times times)
    {
        var mock = Mock.Get(gateway);
        mock.Verify(it => it.RenameProjectAsync(project, name), times);
        mock.Verify(it => it.RenameProjectAsync(It.IsAny<Project>(), It.IsAny<string>()), times);
    }

    /// <summary>どの名前変更要求にも成功応答を返すサービスを用意します。</summary>
    /// <returns>名前変更の要求内容を確認できるテスト用サービス。</returns>
    static IProjectGateway Arrange名前変更が成功するサービス()
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.RenameProjectAsync(It.IsAny<Project>(), It.IsAny<string>())).Returns(Task.CompletedTask);
        return gateway.Object;
    }
}
