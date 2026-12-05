using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Frontend.Blazor.Client.Authentication;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

using static TimeRecords.TimeRecordGatewayMocks;

/// <summary>選択中のプロジェクトタブと表示領域の関連を検証します。</summary>
public sealed class ProjectTabPanelTests : IDisposable
{
    /// <summary>ケースごとにコンポーネントとサービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();

    /// <summary>選択中の未指定タブが記録画面を含む表示領域を参照することを確かめます。</summary>
    [Fact]
    public async Task 選択中の未指定タブは記録画面を含む表示領域を参照します()
    {
        var tested = await ArrangeFor選択中の未指定タブは記録画面を含む表示領域を参照します();

        var selectedTab = tested.FindAll("[role=tab][aria-selected=true]").Should().ContainSingle().Which;
        selectedTab.TextContent.Trim().Should().Be("未指定");

        var panel = tested.FindAll("[role=tabpanel]:not([hidden]):not([aria-hidden=true])").Should().ContainSingle().Which;
        panel.Id.Should().NotBeNullOrWhiteSpace();
        selectedTab.GetAttribute("aria-controls").Should().Be(panel.Id);
        panel.QuerySelectorAll("[data-testid=recording-view]").Should().ContainSingle();
    }

    /// <summary>プロジェクト一覧が空の利用者でログインし、記録画面の配置を代役の要素で識別できるようにします。</summary>
    async Task<IRenderedComponent<Client.App>> ArrangeFor選択中の未指定タブは記録画面を含む表示領域を参照します()
    {
        context.ComponentFactories.AddStub<AuthenticationControls>();
        context.ComponentFactories.AddStub<HealthStatusView>();
        context.ComponentFactories.AddStub<TimeRecorderView>("<div data-testid='recording-view'></div>");
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => ProjectGatewayMocks.Create());
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(_ => 一覧を返す記録サービスを用意する([]).Object);

        var tested = context.Render<Client.App>();
        var authentication = tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;
        await tested.InvokeAsync(() => authentication.Get(it => it.OnCredential).InvokeAsync("google-id-token"));
        return tested;
    }

    /// <summary>このケースの描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
