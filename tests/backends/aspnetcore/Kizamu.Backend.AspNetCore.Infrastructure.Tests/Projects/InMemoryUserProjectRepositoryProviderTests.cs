using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Projects;

/// <summary>プロジェクトのメモリ保存先が、所有者の識別子ごとに共有・分離されることと、同じ識別子の要素だけを置き換えて登録順を保つことを検証します。</summary>
public sealed class InMemoryUserProjectRepositoryProviderTests
{
    /// <summary>利用者ごとに保存先を要求し、その同一性と保存データを確認するためのプロバイダーです。</summary>
    readonly InMemoryUserProjectRepositoryProvider tested = new();
    /// <summary>同じ識別子で保存先を取り直す利用者です。</summary>
    readonly User 本人 = new("first-user");
    /// <summary>本人の保存先との隔離を検証するための別の利用者です。</summary>
    readonly User 別の利用者 = new("second-user");

    /// <summary>本人が登録する既定のプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>開発と区別して登録する既定のプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");

    /// <summary>識別子が同じ別の利用者オブジェクトで要求しても、同一の保存先が返ることを確かめます。</summary>
    [Fact]
    public void 同じ識別子の利用者には同じ保存先が提供されます()
    {
        tested.For(本人).Should().BeSameAs(tested.For(new(本人.Id)));
    }

    /// <summary>異なる利用者識別子で要求すると、それぞれ独立した保存先が返ることを確かめます。</summary>
    [Fact]
    public void 別の利用者には異なる保存先が提供されます()
    {
        tested.For(本人).Should().NotBeSameAs(tested.For(別の利用者));
    }

    /// <summary>同じ識別子で利用者を作り直しても、以前に保存したプロジェクトの名前と識別子を取得できることを確かめます。</summary>
    [Fact]
    public void 同じ識別子の利用者の保存先から以前に登録したプロジェクトを取得できます()
    {
        tested.For(本人).Add(開発);

        tested.For(new(本人.Id)).All.Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("開発", "development"));
    }

    /// <summary>二人の利用者それぞれの保存先は、本人の登録した名前と識別子だけを含むことを確かめます。</summary>
    [Fact]
    public void 二人の利用者の保存先にはそれぞれ本人のプロジェクトだけが含まれます()
    {
        tested.For(本人).Add(開発);
        tested.For(別の利用者).Add(調査);

        tested.For(本人).All.Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("開発", "development"));
        tested.For(別の利用者).All.Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("調査", "research"));
    }

    /// <summary>二件保存済みの保存先で一件を置き換えると成功を返し、同じ識別子の要素だけが変わり登録順が保たれることを確かめます。</summary>
    [Fact]
    public void 保存済みの二件のうち一件を置き換えると成功を返し同じ識別子の要素だけが変わり登録順は保たれます()
    {
        Arrange本人のプロジェクトを登録(開発, 調査);

        tested.For(本人).TryReplace(new("製品開発", 開発.Id!)).Should().BeTrue();

        tested.For(本人).All.Should().BeEquivalentTo(
            [new Project("製品開発", "development"), new Project("調査", "research")],
            options => options.WithStrictOrdering());
    }

    /// <summary>識別子が一致しないときは置き換えに失敗し、登録内容と順序が保たれることを確かめます。</summary>
    [Fact(Skip = "06-保存-02 未登録の識別子での置き換えは未検証です。失敗を返して一覧を維持することを確認するRedで解除します。")]
    public void 未登録の識別子で置き換えると失敗を返し一覧は変わりません()
    {
        Arrange本人のプロジェクトを登録(開発, 調査);

        tested.For(本人).TryReplace(new("製品開発", "missing")).Should().BeFalse();

        tested.For(本人).All.Should().BeEquivalentTo(
            [開発, 調査],
            options => options.WithStrictOrdering());
    }

    /// <summary>登録済みの識別子なら、名前に変更がなくても置き換えが成功することを確かめます。</summary>
    [Fact(Skip = "06-保存-03 同じ名前での置き換えは未検証です。登録済みの識別子で同名の置き換えが成功することを確認するRedで解除します。")]
    public void 登録済みのプロジェクトを同じ名前で置き換えても成功を返します()
    {
        tested.For(本人).Add(開発);

        tested.For(本人).TryReplace(new(開発.Name, 開発.Id!)).Should().BeTrue();
    }

    /// <summary>本人の保存先に二件のプロジェクトを引数の順に登録します。</summary>
    /// <param name="一件目">最初に登録するプロジェクトです。</param>
    /// <param name="二件目">次に登録するプロジェクトです。</param>
    void Arrange本人のプロジェクトを登録(Project 一件目, Project 二件目)
    {
        tested.For(本人).Add(一件目);
        tested.For(本人).Add(二件目);
    }
}
