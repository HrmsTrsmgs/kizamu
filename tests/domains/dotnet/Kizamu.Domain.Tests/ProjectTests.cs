using AwesomeAssertions;

namespace Kizamu.Domain.Tests;

public sealed class ProjectTests
{
    [Fact]
    public void プロジェクトを作成すると指定した名前が設定されます()
    {
        var tested = new Project("プロジェクトA");

        tested.Name.Should().Be("プロジェクトA");
    }

    [Fact]
    public void 保存済みプロジェクトを復元すると識別子が保たれます()
    {
        var tested = new Project("開発", "development");

        tested.Id.Should().Be("development");
    }
}
