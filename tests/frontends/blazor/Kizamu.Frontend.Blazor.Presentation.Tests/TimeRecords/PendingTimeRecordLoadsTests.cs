using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

public sealed class PendingTimeRecordLoadsTests
{
    readonly PendingTimeRecordLoads tested = new();

    [Fact]
    public void 重なった一覧取得にはそれぞれの応答待ちの間に確定した操作だけを順に渡します()
    {
        var 開始した記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);
        var 終了した記録 = 開始した記録.End(DateTimeOffset.UnixEpoch.AddMinutes(1));
        var 次の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch.AddMinutes(2));
        var 最初の取得 = tested.Begin();
        tested.RecordUpdate(開始した記録);
        using var 次の取得 = tested.Begin();

        tested.RecordUpdate(終了した記録);
        最初の取得.Dispose();
        tested.RecordUpdate(次の記録);

        最初の取得.Updates.Should().Equal(開始した記録, 終了した記録);
        次の取得.Updates.Should().Equal(終了した記録, 次の記録);
    }

    [Fact]
    public void 取得を無効化するとそれ以前の一覧は反映できずその後の取得は反映できます()
    {
        using var 先の取得 = tested.Begin();
        using var 重なった取得 = tested.Begin();

        tested.Invalidate();
        using var 再取得 = tested.Begin();

        先の取得.IsCurrent.Should().BeFalse();
        重なった取得.IsCurrent.Should().BeFalse();
        再取得.IsCurrent.Should().BeTrue();
    }
}
