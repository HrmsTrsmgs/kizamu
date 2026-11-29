using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

public sealed class TimeRecordListViewTests : IDisposable
{
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    readonly BunitContext context = new();

    public TimeRecordListViewTests()
    {
        context.ComponentFactories.AddStub<TimeRecordTimesView>();
    }

    [Fact]
    public void 一覧に渡された順に各記録を時刻表示へ渡します()
    {
        var 最初の行の記録 = TimeRecord.Start(開始時刻.AddHours(1));
        var 次の行の記録 = TimeRecord.Start(開始時刻);

        var tested = 一覧を描画する([最初の行の記録, 次の行の記録]);

        var 表示する記録 =
            from 時刻表示 in tested.FindComponents<Stub<TimeRecordTimesView>>()
            select 時刻表示.Instance.Parameters.Get(it => it.Record);
        表示する記録.Should().Equal(最初の行の記録, 次の行の記録);
    }

    [Fact]
    public void 一覧では進行中の記録だけに記録中の印を付けます()
    {
        var tested = 一覧を描画する(
            [TimeRecord.Start(開始時刻).End(開始時刻.AddHours(1)), TimeRecord.Start(開始時刻.AddHours(1))]);

        var 各行の記録中の印 =
            from 印 in tested.FindAll(".record-status")
            select 印.ClassList.Contains("is-active");
        各行の記録中の印.Should().Equal(false, true);
    }

    IRenderedComponent<TimeRecordListView> 一覧を描画する(IReadOnlyList<TimeRecord> records) =>
        context.Render<TimeRecordListView>(parameters => parameters.Add(it => it.Records, records));

    public void Dispose() => context.Dispose();
}
