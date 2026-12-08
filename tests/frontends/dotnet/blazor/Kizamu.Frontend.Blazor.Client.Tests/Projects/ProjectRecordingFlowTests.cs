using System.Collections.Immutable;
using System.Globalization;
using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

using static TimeRecords.TimeRecordGatewayMocks;

/// <summary>プロジェクトの選択による記録一覧の表示と、タブの記録状態の表示を検証します。</summary>
public sealed class ProjectRecordingFlowTests : IDisposable
{
    /// <summary>描画環境をテストごとに分離します。</summary>
    readonly BunitContext context = new();
    /// <summary>認証結果を画面に通知するボタンの代役です。</summary>
    readonly GoogleSignInButtonMock google = new();

    /// <summary>プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます。</summary>
    [Fact]
    public async Task プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます()
    {
        var 開発 = new Project("開発", "development");
        var 調査 = new Project("調査", "research");
        var 開発の開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
        var 調査の開始時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
        var tested =
            await Arrange記録画面を開く(
                [開発, 調査],
                [new(Guid.NewGuid(), 開発の開始時刻, null, 開発), new(Guid.NewGuid(), 調査の開始時刻, null, 調査)]);

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal)).Click();

        tested.FindAll("[aria-label='作業記録一覧'] li time")
            .Select(it => DateTimeOffset.Parse(it.GetAttribute("datetime") ?? string.Empty, CultureInfo.InvariantCulture))
            .Should().Equal(調査の開始時刻);
    }

    /// <summary>記録中と待機中のプロジェクトをタブから区別できます。</summary>
    [Fact]
    public async Task 記録中と待機中のプロジェクトをタブから区別できます()
    {
        var 開発 = new Project("開発", "development");
        var 調査 = new Project("調査", "research");
        var tested =
            await Arrange記録画面を開く(
                [開発, 調査],
                [new(Guid.NewGuid(), DateTimeOffset.Parse("2026-08-01T09:00:00Z"), null, 開発)]);

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("開発", StringComparison.Ordinal))
            .TextContent.Should().Contain("記録中");
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal))
            .TextContent.Should().NotContain("記録中");
    }

    /// <summary>タブを切り替えると選んだプロジェクトの記録中の経過時間が表示されます。</summary>
    [Fact]
    public async Task タブを切り替えると選んだプロジェクトの記録中の経過時間が表示されます()
    {
        var 開発 = new Project("開発", "development");
        var 調査 = new Project("調査", "research");
        var tested =
            await Arrange記録画面を開く(
                [開発, 調査],
                [new(Guid.NewGuid(), DateTimeOffset.Parse("2026-08-01T09:00:00Z"), null, 開発),
                 new(Guid.NewGuid(), DateTimeOffset.Parse("2026-08-01T10:30:00Z"), null, 調査)]);
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("開発", StringComparison.Ordinal)).Click();

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal)).Click();

        tested.Find(".recorder-panel h2").TextContent.Should().Be("調査");
        tested.Find(".recorder-panel .time-record-duration-value").TextContent.Should().Be("0時間30分");
    }

    /// <summary>タブを切り替えるだけでは進行中の記録を終了しません。</summary>
    [Fact]
    public async Task タブを切り替えるだけでは進行中の記録を終了しません()
    {
        var 開発 = new Project("開発", "development");
        var 調査 = new Project("調査", "research");
        var 記録サービス =
            一覧を返す記録サービスを用意する(
                [new(Guid.NewGuid(), DateTimeOffset.Parse("2026-08-01T09:00:00Z"), null, 開発),
                 new(Guid.NewGuid(), DateTimeOffset.Parse("2026-08-01T10:30:00Z"), null, 調査)]);
        var tested = await Arrange記録画面を開く([開発, 調査], () => 記録サービス.Object);
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("開発", StringComparison.Ordinal)).Click();

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal)).Click();

        記録サービス.Verify(it => it.EndTimeRecordAsync(It.IsAny<TimeRecord>()), Times.Never());
    }

    /// <summary>指定したプロジェクトと所属付き記録を返す画面をログイン後の状態で開きます。</summary>
    Task<IRenderedComponent<Client.App>> Arrange記録画面を開く(
        ImmutableArray<Project> projects, ImmutableArray<TimeRecord> records) =>
        Arrange記録画面を開く(projects, () => 一覧を返す記録サービスを用意する(records).Object);

    /// <summary>指定したプロジェクトと記録サービスを使う画面をログイン後の状態で開きます。</summary>
    async Task<IRenderedComponent<Client.App>> Arrange記録画面を開く(
        ImmutableArray<Project> projects, Func<ITimeRecordGateway> createService)
    {
        var projectsGateway = ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(projects));
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(DateTimeOffset.Parse("2026-08-01T11:00:00Z")));
        context.Services.AddSingleton(google.Object);
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => projectsGateway);
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(_ => createService());
        context.ComponentFactories.AddStub<HealthStatusView>();
        var tested = context.Render<Client.App>();
        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        return tested;
    }

    /// <summary>描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
