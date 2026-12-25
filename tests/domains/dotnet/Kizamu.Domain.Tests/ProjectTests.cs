using AwesomeAssertions;

namespace Kizamu.Domain.Tests;

/// <summary>プロジェクトの名前、識別子、アーカイブ状態の保持と、識別子に基づく同一性を検証します。</summary>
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

    /// <summary>プロジェクトを作成すると既定では未アーカイブになります。</summary>
    [Fact]
    public void プロジェクトを作成すると既定では未アーカイブになります()
    {
        var tested = new Project("開発");

        tested.IsArchived.Should().BeFalse();
    }

    /// <summary>プロジェクトを作成すると指定したアーカイブ済みの状態が保たれます。</summary>
    [Fact]
    public void プロジェクトを作成すると指定したアーカイブ済みの状態が保たれます()
    {
        var tested = new Project("開発") { IsArchived = true };

        tested.IsArchived.Should().BeTrue();
    }

    /// <summary>同じ保存済みプロジェクトを別々に復元しても、識別子が一致すれば等値演算子が真を返すことを確かめます。</summary>
    [Fact]
    public void 同じ識別子のプロジェクトは別のインスタンスでも同じプロジェクトとして扱われます()
    {
        (new Project("開発", "development") == new Project("開発", "development")).Should().BeTrue();
    }

    /// <summary>名前が一致していても、識別子が異なれば等値演算子が偽を返すことを確かめます。</summary>
    [Fact]
    public void 識別子が異なるプロジェクトは名前が同じでも別のプロジェクトとして扱われます()
    {
        (new Project("開発", "development") == new Project("開発", "another-development")).Should().BeFalse();
    }

    /// <summary>識別子のないプロジェクト同士は、名前が一致していても別々に作成したものなら等値演算子が偽を返すことを確かめます。</summary>
    [Fact]
    public void 識別子のないプロジェクトは名前が同じでも別のインスタンスなら別のプロジェクトとして扱われます()
    {
        (new Project("開発") == new Project("開発")).Should().BeFalse();
    }

    /// <summary>識別子のないプロジェクトも、自分自身とは等しいと判定されることを確かめます。</summary>
    [Fact]
    public void 識別子のないプロジェクトも同じインスタンスなら同じプロジェクトとして扱われます()
    {
        var tested = new Project("開発");

        tested.Equals(tested).Should().BeTrue();
    }

    /// <summary>名前が異なっていても、識別子が一致すれば等値演算子が真を返すことを確かめます。</summary>
    [Fact(Skip = "[プロジェクトの同一性 3] 名前の違いを同一性の判断に含めないことを守るテストとして解除します。")]
    public void 同じ識別子のプロジェクトは名前が違っても同じプロジェクトとして扱われます()
    {
        (new Project("開発", "development") == new Project("新しい開発", "development")).Should().BeTrue();
    }

    /// <summary>アーカイブ状態が異なっていても、識別子が一致すれば等値演算子が真を返すことを確かめます。</summary>
    [Fact(Skip = "[プロジェクトの同一性 6] アーカイブ状態の違いを同一性の判断に含めないことを守るテストとして解除します。アーカイブ状態を持つC#だけの例です。")]
    public void 同じ識別子のプロジェクトはアーカイブ状態が違っても同じプロジェクトとして扱われます()
    {
        (new Project("開発", "development") == new Project("開発", "development") { IsArchived = true }).Should().BeTrue();
    }

    /// <summary>識別子が一致するプロジェクトを重複として除けるよう、ハッシュコードも等価性と整合することを確かめます。</summary>
    [Fact(Skip = "[プロジェクトの同一性 7] ハッシュコードが識別子による等価性と整合することを守るテストとして解除します。等価性を上書きするC#だけの例です。")]
    public void 同じ識別子のプロジェクトは名前が違っても集合では一件にまとまります()
    {
        new HashSet<Project> { new("開発", "development"), new("新しい開発", "development") }.Should().ContainSingle();
    }
}
