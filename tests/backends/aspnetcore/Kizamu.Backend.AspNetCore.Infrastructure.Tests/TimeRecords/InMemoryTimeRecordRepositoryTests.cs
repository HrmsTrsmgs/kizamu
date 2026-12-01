using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>メモリ上に記録を保持する保存先に、追加・更新・列挙に関する共通契約を適用します。</summary>
public sealed class InMemoryTimeRecordRepositoryTests() : TimeRecordRepositoryContractTests(() => new InMemoryTimeRecordRepository());
