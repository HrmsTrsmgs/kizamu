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
}
