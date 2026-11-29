using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

public sealed class ProjectTabsViewModelTests
{
    readonly ProjectTabsViewModel tested = new();

    [Fact]
    public void プロジェクトを選ぶとそのタブが選択され未指定タブを選ぶと選択対象は未指定に戻ります()
    {
        var プロジェクト = new Project("プロジェクトA");

        tested.SelectProject(プロジェクト);

        tested.SelectedProject.Should().BeSameAs(プロジェクト);

        tested.SelectProject(null);

        tested.SelectedProject.Should().BeNull();
    }

    [Fact]
    public void 登録ダイアログから確定したプロジェクトがタブの一覧に加わります()
    {
        tested.Registration.ProjectName = "プロジェクトA";

        tested.Registration.Register();

        tested.Projects.Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
    }
}
