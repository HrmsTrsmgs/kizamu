using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

[Trait("Category", "Integration")]
public sealed class DatabaseTimeRecordRepositoryContractTests() : TimeRecordRepositoryContractTests(CreateRepository)
{
    static ITimeRecordRepository CreateRepository()
    {
        Assert.Skip("DB保存契約 1: 保存先の接続方法とテスト領域の隔離・破棄を整え、DB実装のRedに着手するときに解除する");
        return new DatabaseTimeRecordRepository("test-storage");
    }
}
