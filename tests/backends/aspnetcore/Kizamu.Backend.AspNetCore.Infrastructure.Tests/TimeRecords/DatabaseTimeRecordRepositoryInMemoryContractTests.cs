using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class DatabaseTimeRecordRepositoryInMemoryContractTests()
    : TimeRecordRepositoryContractTests(() => new DatabaseTimeRecordRepository("Data Source=:memory:"));
