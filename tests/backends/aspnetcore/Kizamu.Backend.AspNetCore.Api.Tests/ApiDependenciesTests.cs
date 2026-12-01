using AwesomeAssertions;
using Kizamu.TestSupport;

namespace Kizamu.Backend.AspNetCore.Api.Tests;

/// <summary>HTTP の入口を構成するアセンブリが依存できる Kizamu の層を検証します。</summary>
public sealed class ApiDependenciesTests
{
    /// <summary>業務 API の直接参照に、Application と Infrastructure 以外の Kizamu アセンブリが含まれないことを確かめます。</summary>
    [Fact]
    public void 業務APIが参照するKizamuの層はApplicationとInfrastructureだけです()
    {
        new AssemblyReferenceInspector(typeof(Program)).Kizamu.Should().BeEquivalentTo("Kizamu.Backend.AspNetCore.Application", "Kizamu.Backend.AspNetCore.Infrastructure");
    }
}
