using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.Projects;

/// <summary>プロジェクト操作の作成時に指定した利用者が、実際の登録先の所有者となることを検証します。</summary>
public sealed class ProjectOperationsFactoryTests
{
    /// <summary>作成した操作から登録すると、指定した利用者に対応する保存先にプロジェクトが渡ることを確かめます。</summary>
    [Fact]
    public void 利用者を指定すると本人の保存先に登録する操作が得られます()
    {
        var 本人 = new User("first-user");
        var repository = new Mock<IProjectRepository>();
        var repositories = new Mock<IUserProjectRepositoryProvider>(MockBehavior.Strict);
        repositories.Setup(it => it.For(本人)).Returns(repository.Object);
        var tested = new ProjectOperationsFactory(repositories.Object);

        tested.For(本人).Register("開発");

        repository.Verify(it => it.Add(It.Is<Project>(project => project.Name == "開発")), Times.Once);
    }
}
