using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Projects;

/// <summary>プロジェクトのメモリ保存先が、所有者の識別子ごとに共有・分離されることを検証します。</summary>
public sealed class InMemoryUserProjectRepositoryProviderTests
{
    /// <summary>同じインスタンスに異なる利用者の保存先を要求し、参照を比較するためのプロバイダーです。</summary>
    readonly InMemoryUserProjectRepositoryProvider tested = new();

    /// <summary>識別子が同じ別の利用者オブジェクトで要求しても、同一の保存先が返ることを確かめます。</summary>
    [Fact]
    public void 同じ識別子の利用者には同じ保存先が提供されます()
    {
        var 本人 = new User("first-user");

        tested.For(本人).Should().BeSameAs(tested.For(new(本人.Id)));
    }

    /// <summary>異なる利用者識別子で要求すると、それぞれ独立した保存先が返ることを確かめます。</summary>
    [Fact]
    public void 別の利用者には異なる保存先が提供されます()
    {
        tested.For(new("first-user")).Should().NotBeSameAs(tested.For(new("second-user")));
    }
}
