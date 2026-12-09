using AwesomeAssertions;
using Kizamu.TestSupport;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests;

/// <summary>Blazorの通信実装が参照するKizamuの層を、アセンブリの直接参照から検証します。</summary>
public sealed class InfrastructureDependenciesTests
{
    /// <summary>Blazorの通信実装アセンブリの直接参照を調べる検査器です。</summary>
    readonly AssemblyReferenceInspector tested = new(typeof(TimeRecordApiClient));

    /// <summary>Blazorの通信実装の直接参照はPresentationとDomainと通信契約に限られます。</summary>
    [Fact]
    public void Blazorの通信実装の直接参照はPresentationとDomainと通信契約に限られます()
    {
        tested.Kizamu.Should().BeEquivalentTo(
            "Kizamu.Frontend.Blazor.Presentation", "Kizamu.Domain", "Kizamu.Api.Contracts");
    }
}
