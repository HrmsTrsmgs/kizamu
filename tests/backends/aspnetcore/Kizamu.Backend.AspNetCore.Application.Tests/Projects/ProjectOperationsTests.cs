using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.Projects;

/// <summary>プロジェクトの登録・一覧取得・名前変更の結果と、保存先への追加・置き換え要求を検証します。</summary>
public sealed class ProjectOperationsTests
{
    /// <summary>追加・置き換えの要求を観測でき、登録済みのプロジェクトを一覧の元として返す保存先です。</summary>
    readonly Mock<IProjectRepository> repository = new();

    /// <summary>ケースごとのテスト用保存先に対する、登録・一覧取得・名前変更の操作です。</summary>
    readonly ProjectOperations tested;

    /// <summary>保存済みの一覧に使う開発プロジェクトです。</summary>
    readonly Project 開発 = new("開発");

    /// <summary>保存済みの一覧に使う調査プロジェクトです。</summary>
    readonly Project 調査 = new("調査");

    /// <summary>登録・一覧取得・名前変更に使う操作を用意します。</summary>
    public ProjectOperationsTests()
    {
        Arrange登録を保持する保存先();
        tested = new(repository.Object);
    }

    /// <summary>登録時に指定名のプロジェクトが一度だけ保存先へ渡ることを確かめます。</summary>
    [Fact]
    public void 登録すると指定された名前のプロジェクトが保存されます()
    {
        tested.Register("開発");

        repository.ShouldHaveReceivedProject("開発", Times.Once());
    }

    /// <summary>登録した名前が呼び出し元への登録結果にも含まれることを確かめます。</summary>
    [Fact]
    public void 登録すると指定された名前が結果に返ります()
    {
        tested.Register("開発").Name.Should().Be("開発");
    }

    /// <summary>複数のプロジェクトを保存した状態から、それぞれの名前を一覧として取得できることを確かめます。</summary>
    [Fact]
    public void 保存済みのプロジェクトの一覧では各プロジェクトの名前を取得できます()
    {
        repository.ArrangeRegisteredProjects([開発, 調査]);
        tested.GetProjects().Select(it => it.Name).Should().BeEquivalentTo("開発", "調査");
    }

    /// <summary>登録で発行された識別子を、同じ保存先の一覧から取得できることを確かめます。</summary>
    [Fact]
    public void 登録したプロジェクトは一覧でも同じ識別子を返します()
    {
        var 登録結果 = tested.Register("開発");

        var 一覧 = tested.GetProjects();

        登録結果.Id.Should().NotBeNullOrWhiteSpace();
        一覧.Select(it => it.Id).Should().Equal(登録結果.Id);
    }

    /// <summary>二件の登録結果に、空でなく互いに異なる識別子が付くことを確かめます。</summary>
    [Fact]
    public void 異なる二つのプロジェクトを登録すると別々の識別子を返します()
    {
        var 開発の登録結果 = tested.Register("開発");

        var 調査の登録結果 = tested.Register("調査");

        開発の登録結果.Id.Should().NotBeNullOrWhiteSpace();
        調査の登録結果.Id.Should().NotBeNullOrWhiteSpace().And.NotBe(開発の登録結果.Id);
    }

    /// <summary>名前変更が、指定した識別子を保った新しい名前のプロジェクトによる置き換えとして保存先へ要求されることを確かめます。</summary>
    [Fact(Skip = "06-業務-01: 名前変更の置き換え要求（コミット 9795e8b2 で実装済み）を確認するテストがなかったため登録した。06-業務のグループを解除対象に選んだときに解除する")]
    public void 名前を変更すると指定した識別子と新しい名前のプロジェクトで置き換えられます()
    {
        tested.Rename("development", "製品開発");

        repository.ShouldHaveReplacedProject("製品開発", "development", Times.Once());
    }

    /// <summary>本人の保存先に対して、指定した二件目だけをアーカイブ済みに置き換えることを確認します。</summary>
    [Fact(Skip = "06-アーカイブ-07 アーカイブ操作は未実装です。指定したプロジェクトだけの置き換えを確認するRedで解除します。")]
    public void 本人の二件のうち二件目を指定するとそのプロジェクトだけがアーカイブ済みに置き換えられます()
    {
        var 置き換え要求 =
            ArrangeFor本人の二件のうち二件目を指定するとそのプロジェクトだけがアーカイブ済みに置き換えられます(
                new("開発", "development"), new("調査", "research"));

        tested.Archive("research");

        var 保存対象 = 置き換え要求.Should().ContainSingle().Which;
        保存対象.Id.Should().Be("research");
        保存対象.IsArchived().Should().BeTrue();
    }

    /// <summary>本人の登録済みプロジェクトを用意し、保存先への置き換え要求を記録します。</summary>
    /// <param name="projects">登録順に並べた本人のプロジェクト。</param>
    /// <returns>置き換えを要求されたプロジェクトの一覧。</returns>
    List<Project> ArrangeFor本人の二件のうち二件目を指定するとそのプロジェクトだけがアーカイブ済みに置き換えられます(
        params Project[] projects)
    {
        List<Project> replacements = [];
        repository.ArrangeRegisteredProjects(projects);
        repository.Setup(it => it.Replace(It.IsAny<Project>())).Callback<Project>(replacements.Add);
        return replacements;
    }

    /// <summary>登録したプロジェクトが後の一覧取得にも含まれる保存先を用意します。</summary>
    void Arrange登録を保持する保存先()
    {
        List<Project> projects = [];
        repository.Setup(it => it.Add(It.IsAny<Project>())).Callback<Project>(projects.Add);
        repository.ArrangeRegisteredProjects(projects);
    }
}
