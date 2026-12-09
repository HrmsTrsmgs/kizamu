using AwesomeAssertions;
using Kizamu.TestSupport;

namespace Kizamu.Domain.Tests;

/// <summary>ドメインが画面・通信・永続化のアセンブリから独立していることを、直接参照から検証します。</summary>
public sealed class DomainDependenciesTests
{
    /// <summary>対象の層から直接参照しているアセンブリを、依存の種類ごとに照合するための検査対象です。</summary>
    readonly AssemblyReferenceInspector tested = new(typeof(TimeRecord));

    /// <summary>DomainはKizamuの他のアセンブリを参照しません。</summary>
    [Fact]
    public void DomainはKizamuの他のアセンブリを参照しません()
    {
        tested.Kizamu.Should().BeEmpty();
    }

    /// <summary>DomainはHTTP関連のアセンブリを参照しません。</summary>
    [Fact]
    public void DomainはHTTP関連のアセンブリを参照しません()
    {
        tested.Http.Should().BeEmpty();
    }

    /// <summary>DomainはJSON関連のアセンブリを参照しません。</summary>
    [Fact]
    public void DomainはJSON関連のアセンブリを参照しません()
    {
        tested.Json.Should().BeEmpty();
    }
}
