using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.TestSupport;
using Moq;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Projects;

public sealed class ProjectTabsViewModelTests
{
    readonly ProjectTabsViewModel tested = new(ProjectGatewayMocks.Create());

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
    public async Task 登録ダイアログから確定したプロジェクトがタブの一覧に加わります()
    {
        tested.Registration.ProjectName = "プロジェクトA";

        await tested.Registration.RegisterAsync();

        tested.Projects.Should().ContainSingle().Which.Name.Should().Be("プロジェクトA");
    }
}
