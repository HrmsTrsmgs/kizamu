using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Projects;

/// <summary>プロジェクトのメモリ保存先が、所有者の識別子ごとに共有・分離されることを検証します。</summary>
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
    /// <summary>別の利用者が登録する既定のプロジェクトです。</summary>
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

        tested.For(new(本人.Id)).CopyAll().Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("開発", "development"));
    }

    /// <summary>二人の利用者それぞれの保存先は、本人の登録した名前と識別子だけを含むことを確かめます。</summary>
    [Fact]
    public void 二人の利用者の保存先にはそれぞれ本人のプロジェクトだけが含まれます()
    {
        tested.For(本人).Add(開発);
        tested.For(別の利用者).Add(調査);

        tested.For(本人).CopyAll().Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("開発", "development"));
        tested.For(別の利用者).CopyAll().Should().ContainSingle().Which.Should().BeEquivalentTo(new Project("調査", "research"));
    }
}
