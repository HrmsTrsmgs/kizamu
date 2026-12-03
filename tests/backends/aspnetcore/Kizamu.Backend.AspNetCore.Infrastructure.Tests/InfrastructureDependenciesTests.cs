using AwesomeAssertions;
using Kizamu.TestSupport;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests;

public sealed class InfrastructureDependenciesTests
{
    [Fact]
    public void Infrastructureが参照するKizamuのアセンブリはApplicationとDomainと入出力ひな型だけです()
    {
        new AssemblyReferenceInspector(typeof(InMemoryTimeRecordRepository)).Kizamu.Should().BeEquivalentTo(
            "Kizamu.Backend.AspNetCore.Application",
            "Kizamu.Domain",
            "Kizamu.DataExchange.Templates");
    }
}
