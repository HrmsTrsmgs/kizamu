using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public abstract class TimeRecordRepositoryListingContractTests(Func<ITimeRecordRepository> createRepository) : IDisposable
{
    protected ITimeRecordRepository Tested { get; } = createRepository();

    [Fact]
    public void 作業記録を追加していない場合は空の一覧を取得できます()
    {
        Tested.CopyAll().Should().BeEmpty();
    }

    [Fact]
    public void 作業記録を一件追加すると一覧にはその記録だけが含まれます()
    {
        var 記録 = TimeRecord.Start(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));
        Tested.Add(記録);

        Tested.CopyAll().Should().Equal([記録]);
    }

    public void Dispose()
    {
        (Tested as IDisposable)?.Dispose();
        GC.SuppressFinalize(this);
    }
}
