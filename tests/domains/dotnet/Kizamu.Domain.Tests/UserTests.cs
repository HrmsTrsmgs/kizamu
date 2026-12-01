using AwesomeAssertions;

namespace Kizamu.Domain.Tests;

/// <summary>利用者の識別子の保持と識別子に基づく等価性を検証します。</summary>
public sealed class UserTests
{
    /// <summary>同じ識別子と別の識別子を比較する基準となる利用者です。</summary>
    readonly User tested = new("user-a");

    /// <summary>生成時に渡した識別子を、その利用者の Id から取得できることを確かめます。</summary>
    [Fact]
    public void 利用者を作成すると指定した識別子が設定されます()
    {
        tested.Id.Should().Be("user-a");
    }

    /// <summary>別々に生成した利用者でも、識別子が一致すれば等値演算子が真を返すことを確かめます。</summary>
    [Fact]
    public void 同じ識別子の利用者は等しくなります()
    {
        (tested == new User("user-a")).Should().BeTrue();
    }

    /// <summary>二人の識別子が異なれば、等値演算子が偽を返すことを確かめます。</summary>
    [Fact]
    public void 異なる識別子の利用者は等しくなりません()
    {
        (tested == new User("user-b")).Should().BeFalse();
    }
}
