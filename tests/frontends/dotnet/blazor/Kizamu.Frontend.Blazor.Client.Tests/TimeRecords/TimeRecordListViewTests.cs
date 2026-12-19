using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>一覧の各行に渡す記録の順序と、進行中の記録に付ける印を検証します。</summary>
public sealed class TimeRecordListViewTests : IDisposable
{
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>一覧に渡す順序と開始時刻順の違いを検証する早い記録です。</summary>
    readonly TimeRecord 早い記録 = TimeRecord.Start(開始時刻);
    /// <summary>早い記録と開始時刻が異なる、進行中の記録です。</summary>
    readonly TimeRecord 遅い記録 = TimeRecord.Start(開始時刻.AddHours(1));

    /// <summary>一覧から各行の時刻表示へ渡った作業記録を観測できる前提を用意します。</summary>
    public TimeRecordListViewTests()
    {
        context.ComponentFactories.AddStub<TimeRecordTimesView>(
            it => $"<span data-record-id=\"{it.Get(view => view.Record).Id}\"></span>");
    }

    /// <summary>一覧に渡された順に各記録を時刻表示へ渡します。</summary>
    [Fact]
    public void 一覧に渡された順に各記録を時刻表示へ渡します()
    {
        var tested = Arrange一覧([遅い記録, 早い記録]);

        var 表示する記録 =
            from 時刻表示 in tested.FindComponents<Stub<TimeRecordTimesView>>()
            select 時刻表示.Instance.Parameters.Get(it => it.Record);
        表示する記録.Should().Equal(遅い記録, 早い記録);
    }

    /// <summary>一覧では進行中の記録だけに記録中の印を付けます。</summary>
    [Fact]
    public void 一覧では進行中の記録だけに記録中の印を付けます()
    {
        var tested = Arrange一覧([早い記録.End(開始時刻.AddHours(1)), 遅い記録]);

        var 記録ごとの印 =
            from 印 in tested.FindAll(".record-status")
            let 行 = 印.Closest("li")
            select (
                行?.QuerySelector("[data-record-id]")?.GetAttribute("data-record-id"),
                印.ClassList.Contains("is-active"));
        記録ごとの印.Should().BeEquivalentTo([(早い記録.Id.ToString(), false), (遅い記録.Id.ToString(), true)]);
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定の記録順で一覧を描画し、各行への受け渡しを検査できるようにします。</summary>
    /// <param name="records">一覧へ渡し、表示順や記録の状態を照合する作業記録群。</param>
    /// <returns>指定された順序の記録を受け取った一覧表示の描画結果。</returns>
    IRenderedComponent<TimeRecordListView> Arrange一覧(IReadOnlyList<TimeRecord> records) =>
        context.Render<TimeRecordListView>(parameters => parameters.Add(it => it.Records, records));
}
