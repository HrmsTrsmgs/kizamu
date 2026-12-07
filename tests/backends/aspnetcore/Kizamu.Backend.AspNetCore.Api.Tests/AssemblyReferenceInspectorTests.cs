using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;
using Kizamu.TestSupport;

namespace Kizamu.Backend.AspNetCore.Api.Tests;

/// <summary>層の境界検査に使う参照先の分類が、実際の HTTP テストの依存を認識することを検証します。</summary>
public sealed class AssemblyReferenceInspectorTests
{
    /// <summary>HTTP クライアント、WebApplicationFactory、JSON を使う既存のテストアセンブリの直接参照です。</summary>
    readonly AssemblyReferenceInspector tested = new(typeof(StartTimeRecordEndpointTests));

    /// <summary>HTTP 関連の参照として、HTTP クライアント・JSON 通信・ASP.NET Core テストホストが抽出されることを確かめます。</summary>
    [Fact]
    public void HttpはHTTPクライアントとASPNetCoreの直接参照を含みます()
    {
        tested.Http.Should().Contain(["System.Net.Http", "System.Net.Http.Json", "Microsoft.AspNetCore.Mvc.Testing"]);
    }

    /// <summary>JSON 関連の参照として、シリアライザーと HTTP 経由の JSON 処理の両方が抽出されることを確かめます。</summary>
    [Fact]
    public void JsonはJSON処理とHTTP経由のJSON処理の直接参照を含みます()
    {
        tested.Json.Should().BeEquivalentTo("System.Text.Json", "System.Net.Http.Json");
    }
}
