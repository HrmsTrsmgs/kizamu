using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.Projects;

/// <summary>プロジェクト操作の作成時に指定した利用者が、実際の登録先の所有者となることを検証します。</summary>
public sealed class ProjectOperationsFactoryTests
{
    /// <summary>ファクトリに指定する利用者です。</summary>
    readonly User 本人 = new("first-user");

    /// <summary>登録されたプロジェクトを確認する本人の保存先です。</summary>
    readonly Mock<IProjectRepository> repository = new();

    /// <summary>本人の保存先を使ってプロジェクト操作を作成する検証対象です。</summary>
    readonly ProjectOperationsFactory tested;

    /// <summary>本人にだけ保存先を提供するファクトリを用意します。</summary>
    public ProjectOperationsFactoryTests()
    {
        var repositories = new Mock<IUserProjectRepositoryProvider>(MockBehavior.Strict);
        repositories.Setup(it => it.For(本人)).Returns(repository.Object);
        tested = new(repositories.Object);
    }

    /// <summary>作成した操作から登録すると、指定した利用者に対応する保存先にプロジェクトが渡ることを確かめます。</summary>
    [Fact]
    public void 利用者を指定すると本人の保存先に登録する操作が得られます()
    {
        tested.For(本人).Register("開発");

        repository.ShouldHaveReceivedProject("開発", Times.Once());
    }
}
