using AwesomeAssertions;
using Kizamu.TestSupport;

namespace Kizamu.Backend.AspNetCore.Api.Tests;

/// <summary>HTTP の入口を構成するアセンブリが依存できる Kizamu の層を検証します。</summary>
public sealed class ApiDependenciesTests
{
    /// <summary>業務APIアセンブリの直接参照を調べる検査器です。</summary>
    readonly AssemblyReferenceInspector tested = new(typeof(Program));

    /// <summary>業務APIがApplication、Infrastructure、通信用DTOのアセンブリだけを参照することを確かめます。</summary>
    [Fact]
    public void 業務APIの直接参照はApplicationとInfrastructureと通信契約に限られます()
    {
        tested.Kizamu.Should().BeEquivalentTo(
            "Kizamu.Backend.AspNetCore.Application", "Kizamu.Backend.AspNetCore.Infrastructure", "Kizamu.Api.Contracts");
    }
}
