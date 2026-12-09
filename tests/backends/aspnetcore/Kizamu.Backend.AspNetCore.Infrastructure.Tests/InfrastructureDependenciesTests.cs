using AwesomeAssertions;
using Kizamu.TestSupport;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests;

/// <summary>保存・認証を担う Infrastructure のアセンブリ参照が、層の境界を保つことを検証します。</summary>
public sealed class InfrastructureDependenciesTests
{
    /// <summary>保存・認証実装のアセンブリの直接参照を調べる検査器です。</summary>
    readonly AssemblyReferenceInspector tested = new(typeof(InMemoryTimeRecordRepository));

    /// <summary>Kizamu への直接参照が ApplicationとDomainに限られることを確かめます。</summary>
    [Fact]
    public void Infrastructureが参照するKizamuのアセンブリはApplicationとDomainだけです()
    {
        tested.Kizamu.Should().BeEquivalentTo(
            "Kizamu.Backend.AspNetCore.Application",
            "Kizamu.Domain");
    }
}
