using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;
using Kizamu.TestSupport;

namespace Kizamu.Backend.AspNetCore.Api.Tests;

public sealed class AssemblyReferenceInspectorTests
{
    // HTTPクライアント、WebApplicationFactory、JSONを使う既存のHTTPテストのアセンブリを調べます。
    readonly AssemblyReferenceInspector 参照先 = new(typeof(StartTimeRecordEndpointTests));

    [Fact]
    public void HttpはHTTPクライアントとASPNetCoreの直接参照を含みます()
    {
        参照先.Http.Should().Contain(["System.Net.Http", "System.Net.Http.Json", "Microsoft.AspNetCore.Mvc.Testing"]);
    }

    [Fact]
    public void JsonはJSON処理とHTTP経由のJSON処理の直接参照を含みます()
    {
        参照先.Json.Should().BeEquivalentTo("System.Text.Json", "System.Net.Http.Json");
    }
}
