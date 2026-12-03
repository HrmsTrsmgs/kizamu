using AwesomeAssertions;

namespace Kizamu.Domain.Tests;

/// <summary>プロジェクトの名前と、復元時に指定した識別子の保持を検証します。</summary>
public sealed class ProjectTests
{
    /// <summary>プロジェクトを作成すると指定した名前が設定されます。</summary>
    [Fact]
    public void プロジェクトを作成すると指定した名前が設定されます()
    {
        var tested = new Project("プロジェクトA");

        tested.Name.Should().Be("プロジェクトA");
    }

    /// <summary>保存済みプロジェクトを復元すると識別子が保たれます。</summary>
    [Fact]
    public void 保存済みプロジェクトを復元すると識別子が保たれます()
    {
        var tested = new Project("開発", "development");

        tested.Id.Should().Be("development");
    }
}
