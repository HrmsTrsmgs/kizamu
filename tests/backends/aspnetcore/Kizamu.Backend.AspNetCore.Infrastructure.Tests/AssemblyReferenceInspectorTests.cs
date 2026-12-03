using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.TestSupport;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests;

/// <summary>Infrastructureアセンブリの直接依存を検査用のJSONから判定できることを確かめます。</summary>
public sealed class AssemblyReferenceInspectorTests
{
    /// <summary>Googleのトークン検証を担うInfrastructureが参照するNewtonsoft.Jsonの直接依存を検出します。</summary>
    [Fact]
    public void JsonはNewtonsoftJsonの直接参照を含みます()
    {
        new AssemblyReferenceInspector(typeof(GoogleIdTokenVerifier)).Json.Should().Contain("Newtonsoft.Json");
    }
}
