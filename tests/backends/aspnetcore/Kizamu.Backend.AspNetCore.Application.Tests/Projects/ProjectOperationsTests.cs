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

    [Fact]
    public void 登録したプロジェクトは一覧でも同じ識別子を返します()
    {
        var tested = 登録を保持するサービスを用意する();
        var 登録結果 = tested.Register("開発");

        var 一覧 = tested.GetProjects();

        登録結果.Id.Should().NotBeNullOrWhiteSpace();
        一覧.Select(it => it.Id).Should().Equal(登録結果.Id);
    }

    [Fact(Skip = "02-HTTP-03 一覧での識別子の保持と一件ずつ確認するため、複数登録の識別子を区別する工程で解除します。")]
    public void 異なる二つのプロジェクトを登録すると別々の識別子を返します()
    {
        var tested = 登録を保持するサービスを用意する();
        var 開発 = tested.Register("開発");

        var 調査 = tested.Register("調査");

        開発.Id.Should().NotBeNullOrWhiteSpace();
        調査.Id.Should().NotBeNullOrWhiteSpace().And.NotBe(開発.Id);
    }

    ProjectOperations 登録を保持するサービスを用意する()
    {
        List<Project> projects = [];
        repository.Setup(it => it.Add(It.IsAny<Project>())).Callback<Project>(projects.Add);
        repository.Setup(it => it.CopyAll()).Returns(projects.ToArray);
        return new(repository.Object);
    }

    void 保存済みのプロジェクトを用意する(params Project[] projects) =>
        repository.Setup(it => it.CopyAll()).Returns(projects);
}
