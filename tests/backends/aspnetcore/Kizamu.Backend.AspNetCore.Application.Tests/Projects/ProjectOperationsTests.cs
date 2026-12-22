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
        ArrangeFor保存済みのプロジェクトの一覧では各プロジェクトの名前を取得できます(開発, 調査);
        tested.GetProjects().Select(it => it.Name).Should().BeEquivalentTo("開発", "調査");
    }

    /// <summary>指定したプロジェクトが保存されている一覧取得の前提を用意します。</summary>
    /// <param name="projects">一覧取得で保存済みとして返すプロジェクト群。</param>
    void ArrangeFor保存済みのプロジェクトの一覧では各プロジェクトの名前を取得できます(params Project[] projects) =>
        repository.SetupGet(it => it.All).Returns(projects);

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

    /// <summary>保存済みのプロジェクトの名前を変更し、成功と改名後の一覧で同じ識別子と新しい名前を取得できることを確かめます。</summary>
    [Fact]
    public void 保存済みのプロジェクトの改名は成功し一覧では識別子を保ったまま新しい名前を返します()
    {
        ArrangeFor保存済みのプロジェクトの改名は成功し一覧では識別子を保ったまま新しい名前を返します(new("開発", "development"));

        tested.TryRename("development", "製品開発").Should().BeTrue();

        var 改名後のプロジェクト = tested.GetProjects().Should().ContainSingle().Which;
        改名後のプロジェクト.Id.Should().Be("development");
        改名後のプロジェクト.Name.Should().Be("製品開発");
    }

    /// <summary>指定したプロジェクトが保存済みで、同じ識別子の置き換えを成功させて後の一覧取得に反映する保存先を用意します。</summary>
    /// <param name="project">保存済みのプロジェクト。</param>
    void ArrangeFor保存済みのプロジェクトの改名は成功し一覧では識別子を保ったまま新しい名前を返します(Project project)
    {
        var 保存済み = project;
        repository.Setup(it => it.TryReplace(It.Is<Project>(replacement => replacement.Id == project.Id)))
            .Callback<Project>(replacement => 保存済み = replacement)
            .Returns(true);
        repository.SetupGet(it => it.All).Returns(() => new[] { 保存済み });
    }

    /// <summary>保存先で対象が見つからなかった場合は、名前変更の呼び出し元にも失敗を返すことを確かめます。</summary>
    [Fact]
    public void 保存先が置き換えに失敗すると名前変更は失敗を返します()
    {
        Arrange置き換えの成否(成功: false);

        tested.TryRename("development", "製品開発").Should().BeFalse();
    }

    /// <summary>名前変更で保存先に置き換えを要求したときの応答を設定します。</summary>
    /// <param name="成功">対象が見つかり置き換えに成功する場合は true。</param>
    void Arrange置き換えの成否(bool 成功) =>
        repository.Setup(it => it.TryReplace(It.IsAny<Project>())).Returns(成功);

    /// <summary>登録したプロジェクトが後の一覧取得にも含まれる保存先を用意します。</summary>
    void Arrange登録を保持する保存先()
    {
        List<Project> projects = [];
        repository.Setup(it => it.Add(It.IsAny<Project>())).Callback<Project>(projects.Add);
        repository.SetupGet(it => it.All).Returns(projects);
    }
}
