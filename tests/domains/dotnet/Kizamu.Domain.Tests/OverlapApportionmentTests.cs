using AwesomeAssertions;

namespace Kizamu.Domain.Tests;

/// <summary>重複時間の配分指定が選択された時間帯と対象記録の口数を保つことを検証します。</summary>
public sealed class OverlapApportionmentTests
{
    /// <summary>一つ目の対象記録の識別子です。</summary>
    readonly Guid 記録AのID = Guid.NewGuid();
    /// <summary>二つ目の対象記録の識別子です。</summary>
    readonly Guid 記録BのID = Guid.NewGuid();
    /// <summary>配分対象の開始時刻です。</summary>
    readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    /// <summary>配分対象の終了時刻です。</summary>
    readonly DateTimeOffset 終了時刻 = new(2026, 8, 1, 10, 0, 0, TimeSpan.Zero);

    /// <summary>指定した開始時刻と終了時刻を取得できることを検証します。</summary>
    [Fact]
    public void 配分を指定すると対象の開始時刻と終了時刻が保たれます()
    {
        var tested = new OverlapApportionment(開始時刻, 終了時刻, ArrangeShares());

        tested.StartedAt.Should().Be(開始時刻);
        tested.EndedAt.Should().Be(終了時刻);
    }

    /// <summary>各作業記録の識別子に対応する口数を取得できることを検証します。</summary>
    [Fact]
    public void 配分を指定すると各記録の口数が保たれます()
    {
        var tested = new OverlapApportionment(開始時刻, 終了時刻, ArrangeShares());

        tested.Shares.Should().HaveCount(2);
        tested.Shares.Should().Contain(記録AのID, 1);
        tested.Shares.Should().Contain(記録BのID, 3);
    }

    /// <summary>二つの記録に対応する口数を準備します。</summary>
    Dictionary<Guid, int> ArrangeShares() =>
        new()
        {
            [記録AのID] = 1,
            [記録BのID] = 3
        };
}
