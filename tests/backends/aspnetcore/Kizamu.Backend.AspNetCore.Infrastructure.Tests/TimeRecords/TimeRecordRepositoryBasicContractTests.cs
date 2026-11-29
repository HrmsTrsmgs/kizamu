using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public abstract class TimeRecordRepositoryBasicContractTests(Func<ITimeRecordRepository> createRepository) : IDisposable
{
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
    public void 空の保存先で記録を更新するとTimeRecordNotFoundExceptionが投げられます()
    {
        var 未保存の記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));
        var 更新する = () => Tested.Update(未保存の記録.Id, it => it.End(未保存の記録.StartedAt.AddMinutes(90)));

        更新する.Should().ThrowExactly<TimeRecordNotFoundException>();
        Tested.All.Should().BeEmpty();
    }

    public void Dispose()
    {
        (Tested as IDisposable)?.Dispose();
        GC.SuppressFinalize(this);
    }
}
