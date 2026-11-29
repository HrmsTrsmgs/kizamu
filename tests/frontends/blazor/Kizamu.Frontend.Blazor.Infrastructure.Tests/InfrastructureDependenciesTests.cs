using AwesomeAssertions;
using Kizamu.TestSupport;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests;

public sealed class InfrastructureDependenciesTests
{
    [Fact]
    public void Blazorの通信実装が参照するKizamuのアセンブリはPresentationとDomainだけです()
    {
        new AssemblyReferenceInspector(typeof(TimeRecordApiClient)).Kizamu.Should().BeEquivalentTo("Kizamu.Frontend.Blazor.Presentation", "Kizamu.Domain");
    }
}
