using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public abstract class TimeRecordRepositoryEmptyListingContractTests(Func<ITimeRecordRepository> createRepository) : IDisposable
{
    protected ITimeRecordRepository Tested { get; } = createRepository();

    [Fact]
    public void 作業記録を追加していない場合は空の一覧を取得できます()
    {
        Tested.CopyAll().Should().BeEmpty();
    }

    public void Dispose()
    {
        (Tested as IDisposable)?.Dispose();
        GC.SuppressFinalize(this);
    }
}
