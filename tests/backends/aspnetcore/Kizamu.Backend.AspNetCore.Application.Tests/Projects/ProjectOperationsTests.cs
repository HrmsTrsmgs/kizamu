using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.Projects;

public sealed class ProjectOperationsTests
{
    readonly Mock<IProjectRepository> repository = new();

    [Fact]
    public void 登録すると指定された名前のプロジェクトが保存されます()
    {
        var tested = new ProjectOperations(repository.Object);

        tested.Register("開発");

        repository.Verify(it => it.Add(It.Is<Project>(project => project.Name == "開発")), Times.Once);
    }

    [Fact]
    public void 登録すると指定された名前が結果に返ります()
    {
        var tested = new ProjectOperations(repository.Object);

        tested.Register("開発").Name.Should().Be("開発");
    }

    [Fact]
    public void 保存済みのプロジェクトの一覧では各プロジェクトの名前を取得できます()
    {
        保存済みのプロジェクトを用意する(new Project("開発"), new Project("調査"));
        var tested = new ProjectOperations(repository.Object);

        tested.GetProjects().Select(it => it.Name).Should().BeEquivalentTo("開発", "調査");
    }

    void 保存済みのプロジェクトを用意する(params Project[] projects) =>
        repository.Setup(it => it.CopyAll()).Returns(projects);
}
