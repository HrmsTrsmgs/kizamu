using AwesomeAssertions;

namespace Kizamu.Domain.Tests;

/// <summary>重複時間の配分指定が選択された時間帯と対象記録の口数を保つことを検証します。</summary>
public sealed class OverlapApportionmentTests
{
    /// <summary>指定した開始時刻・終了時刻と各作業記録の識別子に対応する口数を取得できることを検証します。</summary>
    [Fact(Skip = "配分指定モデル 1: MVP後の配分指定です。選択した時間帯と記録IDごとの口数を持つモデルに着手するときに解除する")]
    public void 配分を指定すると対象の時間帯と各記録の口数が保たれます()
    {
        var 開始時刻 = new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
        var 終了時刻 = 開始時刻.AddHours(1);
        var 記録AのID = Guid.NewGuid();
        var 記録BのID = Guid.NewGuid();

        var tested =
            new OverlapApportionment(
                開始時刻,
                終了時刻,
                new Dictionary<Guid, int>
                {
                    [記録AのID] = 1,
                    [記録BのID] = 3
                });

        tested.StartedAt.Should().Be(開始時刻);
        tested.EndedAt.Should().Be(終了時刻);
        tested.Shares.Should().BeEquivalentTo(new Dictionary<Guid, int>
        {
            [記録AのID] = 1,
            [記録BのID] = 3
        });
    }
}
