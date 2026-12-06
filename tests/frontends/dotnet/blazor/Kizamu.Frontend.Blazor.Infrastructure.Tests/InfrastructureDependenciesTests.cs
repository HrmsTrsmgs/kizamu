using AwesomeAssertions;
using Kizamu.TestSupport;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests;

/// <summary>Blazor Infrastructure アセンブリによる Kizamu アセンブリの直接参照を検証します。</summary>
public sealed class InfrastructureDependenciesTests
{
    /// <summary>直接参照が画面の契約、業務モデル、通信契約、入出力ひな型の4件に限られることを確認します。</summary>
    [Fact]
    public void BlazorのInfrastructureは許可された4つのKizamuアセンブリだけを直接参照します()
    {
        new AssemblyReferenceInspector(typeof(TimeRecordApiClient)).Kizamu.Should()
            .BeEquivalentTo(
                "Kizamu.Frontend.Blazor.Presentation",
                "Kizamu.Domain",
                "Kizamu.Api.Contracts",
                "Kizamu.DataExchange.Templates");
    }
}
