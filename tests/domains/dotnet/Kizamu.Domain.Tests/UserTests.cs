using AwesomeAssertions;

namespace Kizamu.Domain.Tests;

public sealed class UserTests
{
    readonly User tested = new("user-a");

    [Fact]
    public void 利用者を作成すると指定した識別子が設定されます()
    {
        tested.Id.Should().Be("user-a");
    }

    [Fact]
    public void 同じ識別子の利用者は等しくなります()
    {
        (tested == new User("user-a")).Should().BeTrue();
    }

    [Fact]
    public void 異なる識別子の利用者は等しくなりません()
    {
        (tested == new User("user-b")).Should().BeFalse();
    }
}
