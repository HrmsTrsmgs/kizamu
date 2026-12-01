using System.Collections.Concurrent;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public abstract class TimeRecordRepositoryContractTests(Func<ITimeRecordRepository> createRepository) : IDisposable
{
    static readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 次の開始時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
    readonly TimeRecord 最初の記録 = TimeRecord.Start(開始時刻);

    protected ITimeRecordRepository Tested { get; } = createRepository();

    [Fact]
    public void 作業記録を追加していない場合は空の一覧を取得できます()
    {
        Tested.All.Should().BeEmpty();
    }

    [Fact]
    public void 作業記録を一件追加すると一覧にはその記録だけが含まれます()
    {
        var 記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));
        Tested.Add(記録);

        Tested.All.Should().Equal([記録]);
    }

    [Fact]
    public void 作業記録を二件追加すると一覧には両方の記録が追加順に並びます()
    {
        var 開始時刻が早い記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));
        var 開始時刻が遅い記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 10, 30, 0, TimeSpan.Zero));

        Tested.Add(開始時刻が遅い記録);
        Tested.Add(開始時刻が早い記録);

        Tested.All.Should().Equal([開始時刻が遅い記録, 開始時刻が早い記録]);
    }

    [Fact]
    public void 保存した作業記録を終了すると更新結果と再取得した記録に終了時刻が反映されます()
    {
        var 記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));
        Tested.Add(記録);
        var 終了時刻 = 記録.StartedAt.AddMinutes(90);
        var 終了した記録 = new TimeRecord(記録.Id, 記録.StartedAt, 終了時刻);

        Tested.Update(記録.Id, it => it.End(終了時刻)).Should().Be(終了した記録);
        Tested.All.Should().Equal([終了した記録]);
    }

    [Fact]
    public void 作業記録を終了済みに更新すると一覧での位置は変わらず終了時刻が反映されます()
    {
        var 次の開始時刻 = new DateTimeOffset(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
        var 最初の記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));
        var 次の記録 = TimeRecord.Start(次の開始時刻);
        Tested.Add(最初の記録);
        Tested.Add(次の記録);
        var 終了した記録 = 最初の記録.End(次の開始時刻);

        Tested.Update(最初の記録.Id, it => it.End(次の開始時刻)).Should().Be(終了した記録);
        Tested.All.Should().Equal([終了した記録, 次の記録]);
    }

    [Fact]
    public void 空の保存先で記録を更新するとTimeRecordNotFoundExceptionが投げられます()
    {
        var 未保存の記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));
        var 更新する = () => Tested.Update(未保存の記録.Id, it => it.End(未保存の記録.StartedAt.AddMinutes(90)));

        更新する.Should().ThrowExactly<TimeRecordNotFoundException>();
        Tested.All.Should().BeEmpty();
    }

    [Fact]
    public void 未保存の記録を更新するとTimeRecordNotFoundExceptionが投げられ保存済みの記録は変わりません()
    {
        var 保存済みの記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));
        var 未保存の記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 10, 30, 0, TimeSpan.Zero));
        Tested.Add(保存済みの記録);

        var 終了する = () => Tested.Update(未保存の記録.Id, it => it.End(未保存の記録.StartedAt));
        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();

        Tested.All.Should().Equal([保存済みの記録]);
    }

    [Fact]
    public void 更新処理が失敗しても保存済みの記録と一覧の順序は変わりません()
    {
        var 開始時刻 = new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
        var 次の開始時刻 = new DateTimeOffset(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
        var 終了済みの記録 = TimeRecord.Start(開始時刻).End(次の開始時刻);
        var 次の記録 = TimeRecord.Start(次の開始時刻);
        Tested.Add(終了済みの記録);
        Tested.Add(次の記録);

        var 更新する = () => Tested.Update(
            終了済みの記録.Id, it => it.End(次の開始時刻.AddMinutes(30)));

        更新する.Should().ThrowExactly<Kizamu.Domain.TimeRecordAlreadyEndedException>();
        Tested.All.Should().Equal(終了済みの記録, 次の記録);
    }

    [Fact]
    public void 同じ記録へ並行して終了の更新を適用すると一方だけが成功しその更新結果が保存されます()
    {
        Tested.Add(最初の記録);
        var results = new ConcurrentBag<TimeRecord>();
        var errors = new ConcurrentBag<Exception>();

        Parallel.ForEach([次の開始時刻, 次の開始時刻.AddMinutes(30)], endedAt =>
        {
            var error = Record.Exception(() => results.Add(Tested.Update(最初の記録.Id, it => it.End(endedAt))));
            if (error is not null)
                errors.Add(error);
        });

        var 終了した記録 = results.Should().ContainSingle().Which;
        errors.Should().ContainSingle().Which.Should().BeOfType<Kizamu.Domain.TimeRecordAlreadyEndedException>();
        Tested.All.Should().Equal(終了した記録);
    }

    public void Dispose()
    {
        (Tested as IDisposable)?.Dispose();
        GC.SuppressFinalize(this);
    }
}
