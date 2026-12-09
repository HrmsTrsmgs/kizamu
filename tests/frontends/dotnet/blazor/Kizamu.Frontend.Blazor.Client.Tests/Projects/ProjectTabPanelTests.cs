using System.Collections.Immutable;
using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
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
    /// <summary>選択中のプロジェクトタブを識別するセレクターです。</summary>
    const string SelectedTabSelector = "[role=tab][aria-selected=true]";

    /// <summary>表示中のプロジェクトパネルを識別するセレクターです。</summary>
    const string VisiblePanelSelector = "[role=tabpanel]:not([hidden]):not([aria-hidden=true])";

    /// <summary>ケースごとにコンポーネントとサービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();

    /// <summary>選択中の未指定タブが記録画面を含む表示領域を参照することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 選択中の未指定タブは記録画面を含む表示領域を参照します()
    {
        var tested = await Arrangeログインした記録画面();

        var selectedTab = tested.FindAll(SelectedTabSelector).Should().ContainSingle().Which;
        selectedTab.TextContent.Trim().Should().Be("未指定");

        var panel = tested.FindAll(VisiblePanelSelector).Should().ContainSingle().Which;
        panel.Id.Should().NotBeNullOrWhiteSpace();
        selectedTab.GetAttribute("aria-controls").Should().Be(panel.Id);
        panel.QuerySelectorAll("[data-testid=recording-view]").Should().ContainSingle();
    }

    /// <summary>プロジェクトタブを切り替えた前後で、パネルが選択中のタブを名前として参照することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 登録済みのプロジェクトタブを選ぶとパネルの名前がそのプロジェクト名に切り替わります()
    {
        const string projectName = "開発";
        var tested = await Arrangeログインした記録画面(new Project(projectName));

        var initialTab = tested.Find(SelectedTabSelector);
        initialTab.TextContent.Trim().Should().Be("未指定");
        initialTab.Id.Should().NotBeNullOrWhiteSpace();
        tested.Find(VisiblePanelSelector).GetAttribute("aria-labelledby").Should().Be(initialTab.Id);
        tested.FindAll("[id]").Should().ContainSingle(it => it.Id == initialTab.Id);

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Trim() == projectName).Click();

        var selectedTab = tested.Find(SelectedTabSelector);
        selectedTab.TextContent.Trim().Should().Be(projectName);
        selectedTab.Id.Should().NotBeNullOrWhiteSpace();
        tested.Find(VisiblePanelSelector).GetAttribute("aria-labelledby").Should().Be(selectedTab.Id);
        tested.FindAll("[id]").Should().ContainSingle(it => it.Id == selectedTab.Id);
    }

    /// <summary>このケースの描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定されたプロジェクトを持つ利用者がログイン済みで、記録画面の配置を確認できる画面を用意します。</summary>
    /// <param name="projects">ログイン時の一覧応答に含め、タブとして表示する登録済みプロジェクト群。</param>
    /// <returns>未指定タブを初期選択し、記録画面の配置を確認できるログイン済み画面を返すタスク。</returns>
    async Task<IRenderedComponent<Client.App>> Arrangeログインした記録画面(params ImmutableArray<Project> projects)
    {
        context.ComponentFactories.AddStub<AuthenticationControls>();
        context.ComponentFactories.AddStub<HealthStatusView>();
        context.ComponentFactories.AddStub<TimeRecorderView>("<div data-testid='recording-view'></div>");
        context.Services.AddSingleton<Func<string, IProjectGateway>>(
            _ => ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(projects)));
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(_ => 一覧を返す記録サービスを用意する([]).Object);

        var tested = context.Render<Client.App>();
        var authentication = tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;
        await tested.InvokeAsync(() => authentication.Get(it => it.OnCredential).InvokeAsync("google-id-token"));
        return tested;
    }
}
