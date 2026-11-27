using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class InMemoryUserTimeRecordRepositoryProviderTests
{
    [Fact]
    public void 記録のない利用者の保存先を取得すると空の一覧が得られます()
    {
        var tested = new InMemoryUserTimeRecordRepositoryProvider();

        tested.For(new("first-user")).CopyAll().Should().BeEmpty();
    }

    [Fact]
    public void 同じ利用者が並行して開始した作業記録はすべて同じ保存先に残ります()
    {
        var tested = new InMemoryUserTimeRecordRepositoryProvider();
        TimeRecord[] 記録 =
            [.. from _ in Enumerable.Range(0, 32)
                select TimeRecord.Start(DateTimeOffset.UnixEpoch)];

        Parallel.ForEach(記録, record => tested.For(new("same-user")).Add(record));

        tested.For(new("same-user")).CopyAll().Should().BeEquivalentTo(記録);
    }
}
