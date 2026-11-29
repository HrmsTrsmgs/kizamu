using System.Collections.Concurrent;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class InMemoryTimeRecordRepositoryTests
{
    static readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 次の開始時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
    readonly InMemoryTimeRecordRepository tested = new();
    readonly TimeRecord 最初の記録 = TimeRecord.Start(開始時刻);
    readonly TimeRecord 次の記録 = TimeRecord.Start(次の開始時刻);

    [Fact]
    public void 作業記録を追加していない場合は空の一覧を取得できます()
    {
        tested.CopyAll().Should().BeEmpty();
    }

    [Fact]
    public void 作業記録を一件追加すると一覧にはその記録だけが含まれます()
    {
        tested.Add(最初の記録);

        tested.CopyAll().Should().Equal(最初の記録);
    }

    [Fact]
    public void 作業記録を二件追加すると一覧には両方の記録が追加順に並びます()
    {
        tested.Add(次の記録);
        tested.Add(最初の記録);

        tested.CopyAll().Should().Equal(次の記録, 最初の記録);
    }

    [Fact]
    public void 作業記録を終了済みに更新すると一覧での位置は変わらず終了時刻が反映されます()
    {
        tested.Add(最初の記録);
        tested.Add(次の記録);
        var 終了した記録 = 最初の記録.End(次の開始時刻);

        tested.Update(最初の記録.Id, it => it.End(次の開始時刻)).Should().Be(終了した記録);
        tested.CopyAll().Should().Equal(終了した記録, 次の記録);
    }

    [Fact]
    public void 空の保存先で記録を更新するとTimeRecordNotFoundExceptionが投げられます()
    {
        var 更新する = () => tested.Update(最初の記録.Id, it => it.End(次の開始時刻));

        更新する.Should().ThrowExactly<TimeRecordNotFoundException>();
        tested.CopyAll().Should().BeEmpty();
    }

    [Fact]
    public void 未保存の記録を更新するとTimeRecordNotFoundExceptionが投げられ保存済みの記録は変わりません()
    {
        tested.Add(最初の記録);

        var 終了する = () => tested.Update(次の記録.Id, it => it.End(次の開始時刻));
        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();

        tested.CopyAll().Should().Equal(最初の記録);
    }

    [Fact]
    public void 一覧の取得後に記録を追加や更新しても取得済みの一覧は取得時点の内容を保ちます()
    {
        tested.Add(最初の記録);
        var 一覧 = tested.CopyAll();

        tested.Add(次の記録);
        var 終了した記録 = 最初の記録.End(次の開始時刻);
        tested.Update(最初の記録.Id, it => it.End(次の開始時刻));

        一覧.Should().Equal(最初の記録);
        tested.CopyAll().Should().Equal(終了した記録, 次の記録);
    }

    [Fact]
    public void 更新処理が失敗しても保存済みの記録と一覧の順序は変わりません()
    {
        var 終了済みの記録 = new TimeRecord(最初の記録.Id, 開始時刻, 次の開始時刻);
        tested.Add(終了済みの記録);
        tested.Add(次の記録);

        var 更新する = () => tested.Update(
            終了済みの記録.Id, it => it.End(次の開始時刻.AddMinutes(30)));

        更新する.Should().ThrowExactly<Kizamu.Domain.TimeRecordAlreadyEndedException>();
        tested.CopyAll().Should().Equal(終了済みの記録, 次の記録);
    }

    [Fact]
    public void 同じ記録へ並行して終了の更新を適用すると一方だけが成功しその更新結果が保存されます()
    {
        tested.Add(最初の記録);
        var results = new ConcurrentBag<TimeRecord>();
        var errors = new ConcurrentBag<Exception>();

        Parallel.ForEach([次の開始時刻, 次の開始時刻.AddMinutes(30)], endedAt =>
        {
            var error = Record.Exception(() => results.Add(tested.Update(最初の記録.Id, it => it.End(endedAt))));
            if (error is not null)
                errors.Add(error);
        });

        var 終了した記録 = results.Should().ContainSingle().Which;
        errors.Should().ContainSingle().Which.Should().BeOfType<Kizamu.Domain.TimeRecordAlreadyEndedException>();
        tested.CopyAll().Should().Equal(終了した記録);
    }

    [Fact]
    public void 並行して記録を追加し一覧を取得しても各一覧は取得時点の保存順を保ちます()
    {
        TimeRecord[] 記録 =
            [.. from _ in Enumerable.Range(0, 32)
                select TimeRecord.Start(開始時刻)];
        var snapshots = new ConcurrentBag<(TimeRecord AddedRecord, IReadOnlyList<TimeRecord> Records)>();

        Parallel.ForEach(記録, record =>
        {
            tested.Add(record);
            snapshots.Add((record, tested.CopyAll()));
        });

        var 全記録 = tested.CopyAll();
        全記録.Should().BeEquivalentTo(記録);
        foreach (var (追加した記録, 一覧) in snapshots)
        {
            一覧.Should().Contain(追加した記録);
            一覧.Should().Equal(全記録.Take(一覧.Count));
        }
    }
}
