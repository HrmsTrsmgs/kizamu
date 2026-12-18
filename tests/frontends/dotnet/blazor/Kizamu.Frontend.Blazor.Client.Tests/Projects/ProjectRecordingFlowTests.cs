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
    /// <summary>開発の進行中の記録に使用する開始時刻です。</summary>
    static readonly DateTimeOffset 開発の開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>調査の進行中の記録に使用する開始時刻です。</summary>
    static readonly DateTimeOffset 調査の開始時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");
    /// <summary>タブに表示する通常のプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>開発と区別してタブに表示する通常のプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");
    /// <summary>通常の開発プロジェクトに属する進行中の記録です。</summary>
    readonly TimeRecord 開発の進行中の記録;
    /// <summary>通常の調査プロジェクトに属する、開発とは開始時刻の異なる進行中の記録です。</summary>
    readonly TimeRecord 調査の進行中の記録;
    /// <summary>二つのプロジェクトがともに記録中である通常の一覧です。</summary>
    readonly ImmutableArray<TimeRecord> 両方の進行中の記録;

    /// <summary>描画環境をテストごとに分離します。</summary>
    readonly BunitContext context = new();
    /// <summary>認証結果を画面に通知するボタンの代役です。</summary>
    readonly GoogleSignInButtonMock google = new();

    /// <summary>各プロジェクトに異なる開始時刻の進行中の記録を用意します。</summary>
    public ProjectRecordingFlowTests()
    {
        開発の進行中の記録 = new(Guid.NewGuid(), 開発の開始時刻, null, 開発);
        調査の進行中の記録 = new(Guid.NewGuid(), 調査の開始時刻, null, 調査);
        両方の進行中の記録 = [開発の進行中の記録, 調査の進行中の記録];
    }

    /// <summary>ログイン時はプロジェクト一覧の応答を待ち、空でも成功後に作業記録全体を一度だけ取得します。</summary>
    /// <returns>プロジェクト一覧の応答前後の要求を検証し終えるまでのタスク。</returns>
    [Fact(Skip = "07-初回取得-01 初回の一覧取得順は未検証です。Blazorでプロジェクト一覧の成功後に記録を取得することを確認するときに解除します。")]
    public async Task ログイン時はプロジェクト一覧の応答を待ち空でも成功後に作業記録全体を一度だけ取得します()
    {
        var (tested, プロジェクトサービス, 応答, 記録サービス) = Arrangeプロジェクト一覧の応答を保留する画面();

        var ログイン = tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        try
        {
            await tested.WaitForAssertionAsync(() => プロジェクトサービス.ShouldHaveReceivedListRequest(Times.AtLeastOnce()));
            記録サービス.ShouldHaveReceivedListRequest(Times.Never());
        }
        finally
        {
            応答.SetResult([]);
            await ログイン;
        }

        記録サービス.ShouldHaveReceivedListRequest(Times.Once());
    }

    /// <summary>ログイン時にプロジェクト一覧の通信に失敗すると作業記録の取得を開始しません。</summary>
    /// <returns>通信失敗を画面が処理し、一覧要求の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-初回取得-03 初回の通信失敗時の要求は未検証です。Blazorでプロジェクト一覧の通信失敗後に記録を取得しないことを確認するときに解除します。")]
    public async Task ログイン時にプロジェクト一覧の通信に失敗すると作業記録を取得しません()
    {
        var (tested, プロジェクトサービス, 応答, 記録サービス) = Arrangeプロジェクト一覧の応答を保留する画面();

        var ログイン = tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        await tested.WaitForAssertionAsync(() => プロジェクトサービス.ShouldHaveReceivedListRequest(Times.AtLeastOnce()));
        応答.SetException(new ProjectListUnavailableException(new HttpRequestException()));
        await ログイン;

        記録サービス.ShouldHaveReceivedListRequest(Times.Never());
    }

    /// <summary>プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます()
    {
        var tested = await Arrange両方のプロジェクトが記録中の画面();

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal)).Click();

        tested.FindAll("[aria-label='作業記録一覧'] li time")
            .Select(it => DateTimeOffset.Parse(it.GetAttribute("datetime") ?? string.Empty, CultureInfo.InvariantCulture))
            .Should().Equal(調査の開始時刻);
    }

    /// <summary>記録中と待機中のプロジェクトをタブから区別できます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録中と待機中のプロジェクトをタブから区別できます()
    {
        var tested = await Arrange記録画面を開く([開発の進行中の記録]);

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("開発", StringComparison.Ordinal))
            .TextContent.Should().Contain("記録中");
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal))
            .TextContent.Should().NotContain("記録中");
    }

    /// <summary>タブを切り替えると選んだプロジェクトの記録中の経過時間が表示されます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task タブを切り替えると選んだプロジェクトの記録中の経過時間が表示されます()
    {
        var tested = await Arrange両方のプロジェクトが記録中の画面();
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("開発", StringComparison.Ordinal)).Click();

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal)).Click();

        tested.Find(".recorder-panel h2").TextContent.Should().Be("調査");
        tested.Find(".recorder-panel .time-record-duration-value").TextContent.Should().Be("0時間30分");
    }

    /// <summary>タブを切り替えるだけでは進行中の記録を終了しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task タブを切り替えるだけでは進行中の記録を終了しません()
    {
        var (tested, 記録サービス) = await ArrangeForタブを切り替えるだけでは進行中の記録を終了しません();
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("開発", StringComparison.Ordinal)).Click();

        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal)).Click();

        記録サービス.ShouldHaveReceivedAnyEndRequest(Times.Never());
    }

    /// <summary>両方のプロジェクトが記録中の画面と、その終了要求を観測できる記録サービスを用意します。</summary>
    /// <returns>ログイン済みで両方のプロジェクトが記録中の画面と、終了要求を観測できる記録サービスの代役を返すタスク。</returns>
    async Task<(IRenderedComponent<Client.App> Tested, Mock<ITimeRecordGateway> Gateway)> ArrangeForタブを切り替えるだけでは進行中の記録を終了しません()
    {
        var 記録サービス = 一覧を返す記録サービスを用意する(両方の進行中の記録);
        return (await Arrange記録画面を開く(() => 記録サービス.Object), 記録サービス);
    }

    /// <summary>調査の終了ボタンで調査だけを終了し、開発では終了操作を引き続き選べることを確認します。</summary>
    /// <returns>終了要求とタブ切り替え後の検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-接続-03 タブ別の終了操作は未検証です。Blazorでボタンからの終了対象と他方の操作可否を確認するときに解除します。")]
    public async Task 選んだタブの記録だけを終了しても別のタブの記録は引き続き終了できます()
    {
        var (tested, 終了要求) = await ArrangeFor選んだタブの記録だけを終了しても別のタブの記録は引き続き終了できます();
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("調査", StringComparison.Ordinal)).Click();

        await tested.Find(".record-button").ClickAsync(new());

        終了要求.Should().Equal(調査の進行中の記録.Id);
        tested.Find(".record-button").TextContent.Should().Be("記録を開始");
        tested.FindAll("[role=tab]").Single(it => it.TextContent.Contains("開発", StringComparison.Ordinal)).Click();
        var 開発の操作ボタン = tested.Find(".record-button");
        開発の操作ボタン.TextContent.Should().Be("記録を終了");
        開発の操作ボタン.HasAttribute("disabled").Should().BeFalse();
    }

    /// <summary>どちらの記録も終了できる画面を開き、終了を要求した記録IDを順に観測できるようにします。</summary>
    /// <returns>両方が記録中の画面と、終了要求の対象となった記録IDの一覧を返すタスク。</returns>
    async Task<(IRenderedComponent<Client.App> Tested, IReadOnlyList<Guid> EndRequests)>
        ArrangeFor選んだタブの記録だけを終了しても別のタブの記録は引き続き終了できます()
    {
        List<Guid> 終了要求 = [];
        var 記録サービス = 一覧を返す記録サービスを用意する(両方の進行中の記録);
        記録サービス.Setup(it => it.EndTimeRecordAsync(It.IsAny<TimeRecord>()))
            .Callback<TimeRecord>(it => 終了要求.Add(it.Id))
            .ReturnsAsync((TimeRecord it) => it.End(調査の開始時刻.AddMinutes(30)));
        return (await Arrange記録画面を開く(() => 記録サービス.Object), 終了要求);
    }

    /// <summary>描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>両方の一覧要求を観測でき、プロジェクト一覧への応答を後から返せるログイン前の画面を用意します。</summary>
    /// <returns>ログイン前の画面、プロジェクトサービス、一覧応答の完了源、記録サービスのモック。</returns>
    (IRenderedComponent<Client.App> Tested, IProjectGateway Projects, TaskCompletionSource<ImmutableArray<Project>> Response, Mock<ITimeRecordGateway> Records)
        Arrangeプロジェクト一覧の応答を保留する画面()
    {
        var response = new TaskCompletionSource<ImmutableArray<Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var projects = ProjectGatewayMocks.CreateWithListResponse(response.Task);
        var records = 一覧を返す記録サービスを用意する([]);
        return (Arrangeログイン画面(projects, () => records.Object), projects, response, records);
    }

    /// <summary>開発と調査がともに記録中でログイン済みの画面を用意します。</summary>
    /// <returns>ログインし、開発と調査が両方とも記録中の状態になる画面を返すタスク。</returns>
    Task<IRenderedComponent<Client.App>> Arrange両方のプロジェクトが記録中の画面() =>
        Arrange記録画面を開く(両方の進行中の記録);

    /// <summary>開発と調査のプロジェクト、指定された所属付き記録を返す画面をログイン後の状態で開きます。</summary>
    /// <param name="records">ログイン後に作業記録一覧として返す記録群。各記録の所属や時刻を表示の検証に使います。</param>
    /// <returns>指定された作業記録を使用してログインした画面を返すタスク。</returns>
    Task<IRenderedComponent<Client.App>> Arrange記録画面を開く(ImmutableArray<TimeRecord> records) =>
        Arrange記録画面を開く(() => 一覧を返す記録サービスを用意する(records).Object);

    /// <summary>開発と調査のプロジェクト、指定された記録サービスを使う画面をログイン後の状態で開きます。</summary>
    /// <param name="createService">ログイン時に利用者の記録サービスとして設定する代役を生成する関数。</param>
    /// <returns>開発と調査のタブがあり、指定した記録サービスでログイン済みの画面を返すタスク。</returns>
    async Task<IRenderedComponent<Client.App>> Arrange記録画面を開く(Func<ITimeRecordGateway> createService)
    {
        var projectsGateway =
            ProjectGatewayMocks.CreateWithListResponse(Task.FromResult<ImmutableArray<Project>>([開発, 調査]));
        var tested = Arrangeログイン画面(projectsGateway, createService);
        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        return tested;
    }

    /// <summary>指定した二つのサービスで初回の一覧取得を行うログイン前の画面を用意します。</summary>
    /// <param name="projectsGateway">プロジェクト一覧を取得するサービス。</param>
    /// <param name="createService">ログイン時に記録サービスを生成する関数。</param>
    /// <returns>認証結果を通知できるログイン前の画面。</returns>
    IRenderedComponent<Client.App> Arrangeログイン画面(IProjectGateway projectsGateway, Func<ITimeRecordGateway> createService)
    {
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(DateTimeOffset.Parse("2026-08-01T11:00:00Z")));
        context.Services.AddSingleton(google.Object);
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => projectsGateway);
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(_ => createService());
        context.ComponentFactories.AddStub<HealthStatusView>();
        return context.Render<Client.App>();
    }
}
