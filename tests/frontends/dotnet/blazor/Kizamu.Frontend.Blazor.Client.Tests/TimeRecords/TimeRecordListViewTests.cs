using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>一覧の各行に渡す記録の順序と実質時間、進行中の記録に付ける印を検証します。</summary>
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

    /// <summary>時刻表示をスタブにして、行ごとに渡された作業記録を調べられるようにします。</summary>
    public TimeRecordListViewTests()
    {
        context.ComponentFactories.AddStub<TimeRecordTimesView>();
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

    /// <summary>各行の時刻表示には、その行の記録に対して取得した実質時間を、値がないことも含めて渡します。</summary>
    [Fact(Skip = "実質時間 8: 一覧が各記録の実質時間を対応する行へ渡す契約の確認です。一覧の部品の受け渡しをテストで固定するときに解除する")]
    public void 各行の時刻表示にはその行の記録の実質時間を渡します()
    {
        var tested = Arrange一覧(
            [遅い記録, 早い記録.End(開始時刻.AddHours(1))],
            record => record.IsRecording ? null : TimeSpan.FromMinutes(45));

        var 表示する実質時間 =
            from 時刻表示 in tested.FindComponents<Stub<TimeRecordTimesView>>()
            select 時刻表示.Instance.Parameters.Get(it => it.ApportionedDuration);
        表示する実質時間.Should().Equal(null, TimeSpan.FromMinutes(45));
    }

    /// <summary>一覧では進行中の記録だけに記録中の印を付けます。</summary>
    [Fact]
    public void 一覧では進行中の記録だけに記録中の印を付けます()
    {
        var tested = Arrange一覧([早い記録.End(開始時刻.AddHours(1)), 遅い記録]);

        var 各行の記録中の印 =
            from 印 in tested.FindAll(".record-status")
            select 印.ClassList.Contains("is-active");
        各行の記録中の印.Should().Equal(false, true);
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定の記録順で一覧を描画し、各行への受け渡しを検査できるようにします。</summary>
    /// <param name="records">一覧に表示順で渡す記録。</param>
    /// <param name="apportionedDurationFor">各記録の実質時間を返す関数。省略した場合はどの記録にも実質時間がありません。</param>
    /// <returns>描画した一覧。描画環境の破棄とともに解放します。</returns>
    IRenderedComponent<TimeRecordListView> Arrange一覧(
        IReadOnlyList<TimeRecord> records,
        Func<TimeRecord, TimeSpan?>? apportionedDurationFor = null) =>
        context.Render<TimeRecordListView>(
            parameters => parameters
                .Add(it => it.Records, records)
                .Add(it => it.ApportionedDurationFor, apportionedDurationFor ?? (_ => null)));
}
