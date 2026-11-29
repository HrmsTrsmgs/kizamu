using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class DatabaseTimeRecordRepositoryEmptyListingTests()
    : TimeRecordRepositoryEmptyListingContractTests(() => new DatabaseTimeRecordRepository("Data Source=:memory:"));
