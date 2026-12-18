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

    /// <summary>新しく作成したプロジェクトのアーカイブ状態を確認します。</summary>
    [Fact(Skip = "06-アーカイブ-01 アーカイブ状態は未実装です。作成時の状態を確認するRedで解除します。")]
    public void 作成直後のプロジェクトはアーカイブされていません()
    {
        var tested = new Project("開発");

        tested.IsArchived().Should().BeFalse();
    }

    /// <summary>同じ保存済みプロジェクトでアーカイブ操作の前後の状態を確認します。</summary>
    [Fact(Skip = "06-アーカイブ-03 アーカイブ操作は未実装です。アーカイブ済みへの遷移を確認するRedで解除します。")]
    public void 保存済みのプロジェクトをアーカイブするとアーカイブ済みになります()
    {
        var tested = new Project("開発", "development");

        tested.IsArchived().Should().BeFalse();

        tested.Archive().IsArchived().Should().BeTrue();
    }

    /// <summary>アーカイブしても、保存時の識別子と名前で同じプロジェクトを参照できます。</summary>
    [Fact(Skip = "06-アーカイブ-05 アーカイブ操作は未実装です。識別子と名前の維持を確認するRedで解除します。")]
    public void 保存済みのプロジェクトをアーカイブしても識別子と名前は変わりません()
    {
        var tested = new Project("開発", "development");

        var アーカイブ後 = tested.Archive();

        アーカイブ後.Id.Should().Be("development");
        アーカイブ後.Name.Should().Be("開発");
    }
}
