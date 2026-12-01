using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>統合用のデータベース接続で実施する作業記録の共通契約テストです。</summary>
[Trait("Category", "Integration")]
public sealed class DatabaseTimeRecordRepositoryContractTests() : TimeRecordRepositoryContractTests(CreateRepository)
{
    /// <summary>統合用の保存領域を分離・破棄できる構成が整うまで、この接続を使う契約ケースを保留します。</summary>
    static ITimeRecordRepository CreateRepository()
    {
        Assert.Skip("DB保存契約 1: 保存先の接続方法とテスト領域の隔離・破棄を整え、DB実装のRedに着手するときに解除する");
        return new DatabaseTimeRecordRepository("test-storage");
    }
}
