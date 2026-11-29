using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.TestSupport;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests;

public sealed class AssemblyReferenceInspectorTests
{
    [Fact]
    public void JsonはNewtonsoftJsonの直接参照を含みます()
    {
        new AssemblyReferenceInspector(typeof(GoogleIdTokenVerifier)).Json.Should().Contain("Newtonsoft.Json");
    }
}
