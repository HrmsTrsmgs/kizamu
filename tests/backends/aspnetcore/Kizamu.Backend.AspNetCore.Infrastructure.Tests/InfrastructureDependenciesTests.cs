using AwesomeAssertions;
using Kizamu.TestSupport;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests;

/// <summary>保存・認証を担う Infrastructure のアセンブリ参照が、層の境界を保つことを検証します。</summary>
public sealed class InfrastructureDependenciesTests
{
    /// <summary>Kizamu の他層への直接参照が Application と Domain に限られることを確かめます。</summary>
    [Fact]
    public void Infrastructureが参照するKizamuの層はApplicationとDomainだけです()
    {
        new AssemblyReferenceInspector(typeof(InMemoryTimeRecordRepository)).Kizamu.Should().BeEquivalentTo("Kizamu.Backend.AspNetCore.Application", "Kizamu.Domain");
    }
}
