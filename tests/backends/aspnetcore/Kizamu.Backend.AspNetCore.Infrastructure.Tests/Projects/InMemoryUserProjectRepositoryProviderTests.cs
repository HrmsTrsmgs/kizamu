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

    /// <summary>二件保存済みの保存先で一件を置き換えても、同じ識別子の要素だけが変わり登録順が保たれることを確かめます。</summary>
    [Fact(Skip = "06-保存-01: メモリ保存先の置き換えを確認するテストがなかったため登録した。06-保存のグループを解除対象に選んだときに解除する")]
    public void 保存済みの二件のうち一件を置き換えると同じ識別子の要素だけが変わり登録順は保たれます()
    {
        ArrangeFor保存済みの二件のうち一件を置き換えると同じ識別子の要素だけが変わり登録順は保たれます();

        tested.For(本人).Replace(new("製品開発", 開発.Id!));

        tested.For(本人).All.Should().BeEquivalentTo(
            [new Project("製品開発", "development"), new Project("調査", "research")],
            options => options.WithStrictOrdering());
    }

    /// <summary>本人の保存先に開発と調査を、この順で登録した前提を用意します。</summary>
    void ArrangeFor保存済みの二件のうち一件を置き換えると同じ識別子の要素だけが変わり登録順は保たれます()
    {
        tested.For(本人).Add(開発);
        tested.For(本人).Add(調査);
    }

    /// <summary>本人の識別子で保存先を取り直しても、置き換えたプロジェクトのアーカイブ状態が残ります。</summary>
    [Fact(Skip = "06-アーカイブ-09 アーカイブ状態は未実装です。保存後に取り直した状態を確認するRedで解除します。")]
    public void アーカイブ済みに置き換えたプロジェクトは本人の保存先を取り直してもアーカイブ済みです()
    {
        var 保存先 = tested.For(本人);
        保存先.Add(開発);

        保存先.Replace(開発.Archive());

        var 保存後 = tested.For(new(本人.Id)).All.Should().ContainSingle().Which;
        保存後.Id.Should().Be(開発.Id);
        保存後.IsArchived().Should().BeTrue();
    }
}
