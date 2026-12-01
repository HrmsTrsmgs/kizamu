using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.Projects;

/// <summary>プロジェクト登録・一覧取得の結果と、保存先に渡される名前を検証します。</summary>
public sealed class ProjectOperationsTests
{
    /// <summary>登録されたプロジェクトを観測し、一覧の元となるプロジェクトを指定できる保存先です。</summary>
    readonly Mock<IProjectRepository> repository = new();

    /// <summary>登録時に指定名のプロジェクトが一度だけ保存先へ渡ることを確かめます。</summary>
    [Fact]
    public void 登録すると指定された名前のプロジェクトが保存されます()
    {
        var tested = new ProjectOperations(repository.Object);

        tested.Register("開発");

        repository.Verify(it => it.Add(It.Is<Project>(project => project.Name == "開発")), Times.Once);
    }

    /// <summary>登録した名前が呼び出し元への登録結果にも含まれることを確かめます。</summary>
    [Fact]
    public void 登録すると指定された名前が結果に返ります()
    {
        var tested = new ProjectOperations(repository.Object);

        tested.Register("開発").Name.Should().Be("開発");
    }

    /// <summary>複数のプロジェクトを保存した状態から、それぞれの名前を一覧として取得できることを確かめます。</summary>
    [Fact]
    public void 保存済みのプロジェクトの一覧では各プロジェクトの名前を取得できます()
    {
        保存済みのプロジェクトを用意する(new Project("開発"), new Project("調査"));
        var tested = new ProjectOperations(repository.Object);

        tested.GetProjects().Select(it => it.Name).Should().BeEquivalentTo("開発", "調査");
    }

    /// <summary>保存先から指定したプロジェクトが返るように設定し、一覧の取得を検証できるようにします。</summary>
    void 保存済みのプロジェクトを用意する(params Project[] projects) =>
        repository.Setup(it => it.CopyAll()).Returns(projects);
}
