using AwesomeAssertions;
using Kizamu.TestSupport;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Application.Tests;

/// <summary>作業記録のユースケースが Domain 以外の Kizamu 層や通信・JSON 処理に直接依存しないことを検証します。</summary>
public sealed class ApplicationDependenciesTests
{
    /// <summary>作業記録操作のアセンブリについて、実際にコンパイルされた直接参照を調べるための検査器です。</summary>
    readonly AssemblyReferenceInspector tested = new(typeof(TimeRecordOperations));

    /// <summary>Kizamu のアセンブリへの直接参照が Domain だけであることを確かめます。</summary>
    [Fact]
    public void Applicationが参照するKizamuの層はDomainだけです()
    {
        tested.Kizamu.Should().Equal("Kizamu.Domain");
    }

    /// <summary>Application のアセンブリに HTTP 関連の直接参照が含まれないことを確かめます。</summary>
    [Fact]
    public void ApplicationはHTTP関連のアセンブリを参照しません()
    {
        tested.Http.Should().BeEmpty();
    }

    /// <summary>Application のアセンブリに JSON 関連の直接参照が含まれないことを確かめます。</summary>
    [Fact]
    public void ApplicationはJSON関連のアセンブリを参照しません()
    {
        tested.Json.Should().BeEmpty();
    }
}
