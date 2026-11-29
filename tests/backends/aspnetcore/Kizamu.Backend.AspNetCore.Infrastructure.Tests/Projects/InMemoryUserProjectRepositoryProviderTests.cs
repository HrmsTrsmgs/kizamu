using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Projects;

public sealed class InMemoryUserProjectRepositoryProviderTests
{
    readonly InMemoryUserProjectRepositoryProvider tested = new();

    [Fact]
    public void 同じ識別子の利用者には同じ保存先が提供されます()
    {
        var 本人 = new User("first-user");

        tested.For(本人).Should().BeSameAs(tested.For(new(本人.Id)));
    }

    [Fact]
    public void 別の利用者には異なる保存先が提供されます()
    {
        tested.For(new("first-user")).Should().NotBeSameAs(tested.For(new("second-user")));
    }
}
