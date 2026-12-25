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

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

using static TimeRecordGatewayMocks;

/// <summary>ログイン後の記録画面から検索を開閉し、全プロジェクトの記録を検索できることを検証します。</summary>
public sealed class TimeRecordSearchFlowTests : IDisposable
{
    /// <summary>検索欄の領域を識別するセレクターです。</summary>
    const string SearchSelector = ".time-record-search";

    /// <summary>所属のない記録の開始時刻です。</summary>
    static readonly DateTimeOffset 未指定の開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>開発に属する記録の開始時刻です。</summary>
    static readonly DateTimeOffset 開発の開始時刻 = DateTimeOffset.Parse("2026-08-01T10:30:00Z");

    /// <summary>タブと検索の選択肢に表示するプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>描画環境をテストごとに分離します。</summary>
    readonly BunitContext context = new();
    /// <summary>認証結果を画面に通知するボタンの代役です。</summary>
    readonly GoogleSignInButtonMock google = new();

    /// <summary>記録画面を開いた直後は検索欄を表示しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "記録検索・Blazor画面への接続 1: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public async Task 記録画面を開いた直後は検索欄を表示しません()
    {
        var tested = await Arrange記録画面();

        tested.FindAll("button").Should().ContainSingle(it => it.TextContent == "記録を検索");
        tested.FindAll(SearchSelector).Should().BeEmpty();
    }

    /// <summary>検索を開くと選択中のタブにかかわらずすべてのプロジェクトの記録が表示されます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "記録検索・Blazor画面への接続 2: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public async Task 検索を開くと選択中のタブにかかわらずすべてのプロジェクトの記録が表示されます()
    {
        var tested = await Arrange記録画面();

        ボタンを押す(tested, "記録を検索");

        検索結果の開始時刻(tested).Should().Equal(未指定の開始時刻, 開発の開始時刻);
    }

    /// <summary>検索で登録済みのプロジェクトを選ぶとそのプロジェクトの記録だけが表示されます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "記録検索・Blazor画面への接続 3: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public async Task 検索で登録済みのプロジェクトを選ぶとそのプロジェクトの記録だけが表示されます()
    {
        var tested = await Arrange記録画面();
        ボタンを押す(tested, "記録を検索");

        tested.Find($"{SearchSelector} select").Change(
            tested.FindAll($"{SearchSelector} option").Single(it => it.TextContent == "開発").GetAttribute("value"));

        検索結果の開始時刻(tested).Should().Equal(開発の開始時刻);
    }

    /// <summary>開いた検索を閉じると検索欄が表示されなくなります。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "記録検索・Blazor画面への接続 4: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public async Task 開いた検索を閉じると検索欄が表示されなくなります()
    {
        var tested = await Arrange記録画面();
        ボタンを押す(tested, "記録を検索");

        ボタンを押す(tested, "検索を閉じる");

        tested.FindAll(SearchSelector).Should().BeEmpty();
    }

    /// <summary>描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定した表示名のボタンを押します。</summary>
    /// <param name="tested">ボタンを表示している画面。</param>
    /// <param name="name">ボタンに表示されている文字列。</param>
    static void ボタンを押す(IRenderedComponent<Client.App> tested, string name) =>
        tested.FindAll("button").Single(it => it.TextContent == name).Click();

    /// <summary>検索欄の一覧に表示されている記録の開始時刻を表示順に取得します。</summary>
    /// <param name="tested">検索欄を開いている画面。</param>
    /// <returns>検索結果の各行に表示された開始時刻。記録中の記録だけを表示している前提です。</returns>
    static IEnumerable<DateTimeOffset> 検索結果の開始時刻(IRenderedComponent<Client.App> tested) =>
        from 開始時刻欄 in tested.FindAll($"{SearchSelector} li time")
        select DateTimeOffset.Parse(開始時刻欄.GetAttribute("datetime") ?? string.Empty, CultureInfo.InvariantCulture);

    /// <summary>所属のない記録と開発の記録が一件ずつあり、未指定タブを選択しているログイン済みの画面を用意します。</summary>
    /// <returns>プロジェクトと記録の一覧を取得し終えた画面を返すタスク。</returns>
    async Task<IRenderedComponent<Client.App>> Arrange記録画面()
    {
        var projects = ProjectGatewayMocks.CreateWithListResponse(Task.FromResult<ImmutableArray<Project>>([開発]));
        var records = 一覧を返す記録サービスを用意する(
            [TimeRecord.Start(未指定の開始時刻), TimeRecord.Start(開発の開始時刻, 開発)]);
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(DateTimeOffset.Parse("2026-08-01T11:00:00Z")));
        context.Services.AddSingleton(google.Object);
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => projects);
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(_ => records.Object);
        context.ComponentFactories.AddStub<HealthStatusView>();
        var tested = context.Render<Client.App>();
        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));
        return tested;
    }
}
