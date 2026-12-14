using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.TestSupport;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests;

/// <summary>Infrastructureアセンブリの直接参照からJSON処理に関する依存を抽出できることを確かめます。</summary>
public sealed class AssemblyReferenceInspectorTests
{
    /// <summary>トークン検証実装のアセンブリの直接参照を調べる検証対象です。</summary>
    readonly AssemblyReferenceInspector tested = new(typeof(GoogleIdTokenVerifier));

    /// <summary>Googleのトークン検証を担うInfrastructureが参照するNewtonsoft.Jsonの直接依存を検出します。</summary>
    [Fact]
    public void JsonはNewtonsoftJsonの直接参照を含みます()
    {
        tested.Json.Should().Contain("Newtonsoft.Json");
    }
}
