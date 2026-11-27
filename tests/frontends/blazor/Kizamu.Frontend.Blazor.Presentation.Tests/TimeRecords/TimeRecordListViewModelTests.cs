using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

public sealed class TimeRecordListViewModelTests
{
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    readonly TimeRecord 先に開始した記録 = new(Guid.Parse("019cde5b-4c00-7000-8000-000000000001"), 開始時刻, null);
    readonly TimeRecord 次に開始した記録 = new(Guid.Parse("019cdeac-b600-7000-8000-000000000002"), 開始時刻, null);
    readonly TimeRecordListViewModel tested = new();

    [Fact]
    public void 一覧にない記録は各記録の最新状態を取得中に始めた順に追加します()
    {
        var 終了した記録 = 先に開始した記録.End(開始時刻.AddHours(1));

        tested.ApplyLoadedRecords([], [先に開始した記録, 次に開始した記録, 終了した記録]);

        tested.Records.Should().Equal(終了した記録, 次に開始した記録);
    }

    [Fact]
    public void 取得した一覧に同じ識別子の記録が複数あっても各位置で最後の更新を反映します()
    {
        var 終了した記録 = 先に開始した記録.End(開始時刻.AddHours(1));

        tested.ApplyLoadedRecords(
            [先に開始した記録, 次に開始した記録, 先に開始した記録],
            [先に開始した記録, 終了した記録]);

        tested.Records.Should().Equal(終了した記録, 次に開始した記録, 終了した記録);
    }

    [Fact]
    public void 開始した記録は既存の記録一覧の末尾に追加します()
    {
        tested.ApplyLoadedRecords([先に開始した記録], []);

        tested.ApplyStartedRecord(次に開始した記録);

        tested.Records.Should().Equal(先に開始した記録, 次に開始した記録);
    }

    [Fact]
    public void 終了した記録は一覧の元の位置で更新します()
    {
        tested.ApplyLoadedRecords([先に開始した記録, 次に開始した記録], []);
        var 終了した記録 = 次に開始した記録.End(開始時刻.AddHours(1));

        tested.ApplyEndedRecord(終了した記録);

        tested.Records.Should().Equal(先に開始した記録, 終了した記録);
    }
}
