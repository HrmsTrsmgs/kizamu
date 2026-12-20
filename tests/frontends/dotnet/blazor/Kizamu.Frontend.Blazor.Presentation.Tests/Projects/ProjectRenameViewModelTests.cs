using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

/// <summary>名前変更の対象を切り替えた際の対象と入力状態を検証します。</summary>
public sealed class ProjectRenameViewModelTests
{
    /// <summary>変更を保存せずに切り替えるたびに、名前変更の対象と入力欄が選んだプロジェクトとその現在名になります。</summary>
    [Fact]
    public void 名前変更の対象を切り替えると選択対象と入力欄が切り替わり未保存の入力は戻りません()
    {
        var tested = new ProjectRenameViewModel();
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
}
