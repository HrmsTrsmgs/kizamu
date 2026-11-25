using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class InMemoryUserTimeRecordStoreTests
{
    [Fact]
    public void 同じ利用者が並行して開始した作業記録はすべて同じ保存先に残ります()
    {
        var tested = new InMemoryUserTimeRecordStore();
        var 記録 = Enumerable.Range(0, 32).Select(_ => TimeRecord.Start(DateTimeOffset.UnixEpoch)).ToArray();

        Parallel.ForEach(記録, record => tested.GetOrCreate(new("same-user")).Add(record));

        var 保存先 = tested.Find(new("same-user"));
        保存先.Should().NotBeNull();
        保存先.CopyAll().Should().BeEquivalentTo(記録);
    }
}
