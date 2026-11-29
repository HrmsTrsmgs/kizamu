using AwesomeAssertions;
using Kizamu.TestSupport;

namespace Kizamu.Backend.AspNetCore.Api.Tests;

public sealed class ApiDependenciesTests
{
    [Fact]
    public void 業務APIが参照するKizamuの層はApplicationとInfrastructureだけです()
    {
        new AssemblyReferenceInspector(typeof(Program)).Kizamu.Should().BeEquivalentTo("Kizamu.Backend.AspNetCore.Application", "Kizamu.Backend.AspNetCore.Infrastructure");
    }
}
