using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>SQLite の接続ごとのインメモリデータベースに、作業記録保存先の共通契約を適用します。</summary>
public sealed class DatabaseTimeRecordRepositoryInMemoryContractTests()
    : TimeRecordRepositoryContractTests(() => new DatabaseTimeRecordRepository("Data Source=:memory:"));
