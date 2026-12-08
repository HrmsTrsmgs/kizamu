using AwesomeAssertions;
using Kizamu.TestSupport;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests;

/// <summary>記録画面の状態と操作を担う層がHTTP・JSON実装に依存しないことを検証します。</summary>
public sealed class PresentationDependenciesTests
{
    /// <summary>対象の層から直接参照しているアセンブリを、依存の種類ごとに照合するための検査対象です。</summary>
    readonly AssemblyReferenceInspector tested = new(typeof(TimeRecorderViewModel));

    /// <summary>BlazorのPresentationが参照するKizamuのアセンブリはDomainだけです。</summary>
    [Fact]
    public void BlazorのPresentationが参照するKizamuのアセンブリはDomainだけです()
    {
        tested.Kizamu.Should().Equal("Kizamu.Domain");
    }

    /// <summary>BlazorのPresentationはHTTP通信やWebサーバー用のアセンブリを参照しません。</summary>
    [Fact]
    public void BlazorのPresentationはHTTP通信やWebサーバー用のアセンブリを参照しません()
    {
        tested.Http.Should().BeEmpty();
    }

    /// <summary>BlazorのPresentationはJSON処理用のアセンブリを参照しません。</summary>
    [Fact]
    public void BlazorのPresentationはJSON処理用のアセンブリを参照しません()
    {
        tested.Json.Should().BeEmpty();
    }
}
