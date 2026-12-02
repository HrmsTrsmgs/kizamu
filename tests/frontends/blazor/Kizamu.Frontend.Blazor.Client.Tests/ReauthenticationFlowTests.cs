using System.Collections.Immutable;
using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

using static TimeRecords.TimeRecordGatewayMocks;

/// <summary>失効した認証で記録操作を続けられない場合の表示と、前後のログインセッションの分離を検証します。</summary>
public sealed class ReauthenticationFlowTests : IDisposable
{
    /// <summary>認証を再確認できなかったときに画面へ表示される再ログインの案内文です。</summary>
    const string 案内 = "認証を確認できませんでした。もう一度Googleでログインしてください。";
    /// <summary>認証切れを開始操作と終了操作の両方で再現するうち、終了対象に使う進行中の記録です。</summary>
    static readonly TimeRecord 記録 = TimeRecord.Start(DateTimeOffset.Parse("2026-08-01T09:00:00Z"));
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>JavaScriptを起動せずに描画要求と認証結果の通知を扱うボタンの代役です。</summary>
    readonly GoogleSignInButtonMock google = new();
    /// <summary>最初のログインに対応し、認証切れや通信失敗を再現する記録サービスです。</summary>
    readonly Mock<ITimeRecordGateway> service = 一覧を返す記録サービスを用意する([]);
    /// <summary>再ログイン後の要求と旧セッションの要求を区別するための記録サービスです。</summary>
    readonly Mock<ITimeRecordGateway> 次のサービス = 一覧を返す記録サービスを用意する([]);
    /// <summary>各セッションのサービスを生成するときに渡された認証結果を順番に保持します。</summary>
    readonly List<string> 受け取ったトークン = [];

    /// <summary>再ログイン前後で異なるサービスを返し、旧認証の遅延応答を分離できる画面を用意します。</summary>
    public ReauthenticationFlowTests()
    {
        context.Services.AddSingleton(google.Object);
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => ProjectGatewayMocks.Create());
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(記録.StartedAt));
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(token =>
        {
            受け取ったトークン.Add(token);
            return 受け取ったトークン.Count == 1 ? service.Object : 次のサービス.Object;
        });
        context.ComponentFactories.AddStub<HealthStatusView>();
    }

    /// <summary>初回一覧で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます。</summary>
    [Fact]
    public async Task 初回一覧で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます()
    {
        一覧取得を認証エラーにする();
        var tested = context.Render<Client.App>();

        await ログインする(tested);

        tested.WaitForAssertion(() => tested.Find("[role='alert']").TextContent.Should().Be(案内));
        tested.FindComponents<TimeRecorderView>().Should().BeEmpty();
        tested.FindAll("[role='tablist']").Should().BeEmpty();
        tested.FindAll("button").Should().BeEmpty();
        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>記録の開始で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます。</summary>
    [Fact]
    public async Task 記録の開始で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます()
    {
        開始を認証エラーにする();
        var tested = context.Render<Client.App>();
        await ログインする(tested);

        tested.Find(".record-button").Click();

        tested.WaitForAssertion(() => tested.Find("[role='alert']").TextContent.Should().Be(案内));
        tested.FindComponents<TimeRecorderView>().Should().BeEmpty();
        tested.FindAll("[role='tablist']").Should().BeEmpty();
        tested.FindAll("button").Should().BeEmpty();
        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>記録の終了で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます。</summary>
    [Fact]
    public async Task 記録の終了で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます()
    {
        一覧の応答を設定する(service, [記録]);
        終了を認証エラーにする();
        var tested = context.Render<Client.App>();
        await ログインする(tested);
        tested.Find(".record-button").TextContent.Should().Be("記録を終了");

        tested.Find(".record-button").Click();

        tested.WaitForAssertion(() => tested.Find("[role='alert']").TextContent.Should().Be(案内));
        tested.FindComponents<TimeRecorderView>().Should().BeEmpty();
        tested.FindAll("[role='tablist']").Should().BeEmpty();
        tested.FindAll("button").Should().BeEmpty();
        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>再ログインすると案内を消して新しい認証結果で空の記録画面を開きます。</summary>
    [Fact]
    public async Task 再ログインすると案内を消して新しい認証結果で空の記録画面を開きます()
    {
        一覧の応答を設定する(service, [記録]);
        終了を認証エラーにする();
        var tested = context.Render<Client.App>();
        await ログインする(tested);
        tested.Find(".record-button").Click();
        tested.WaitForAssertion(() => tested.Find("[role='alert']").TextContent.Should().Be(案内));

        await ログインする(tested, "next-id-token");

        tested.FindAll("[role='alert']").Should().BeEmpty();
        tested.Find(".record-button").TextContent.Should().Be("記録を開始");
        tested.Find(".record-button").HasAttribute("disabled").Should().BeFalse();
        tested.Find(".records-list").Children.Should().BeEmpty();
        受け取ったトークン.Should().Equal("google-id-token", "next-id-token");
        次のサービス.ShouldHaveReceivedListRequest(Times.Once());
    }

    /// <summary>通常の通信失敗では未確認の案内とログアウト操作を維持します。</summary>
    [Fact]
    public async Task 通常の通信失敗では未確認の案内とログアウト操作を維持します()
    {
        一覧取得を失敗させる(new HttpRequestException());
        var tested = context.Render<Client.App>();

        await ログインする(tested);

        tested.Find("[role='alert']").TextContent.Should().Be("通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。");
        tested.Find("button").TextContent.Should().Be("ログアウト");
        tested.FindComponents<TimeRecorderView>().Should().ContainSingle();
        google.ShouldHaveReceivedRenderRequest(Times.Once());
    }

    /// <summary>前の画面の一覧が後から認証エラーになっても再ログインした記録画面を閉じません。</summary>
    [Fact]
    public async Task 前の画面の一覧が後から認証エラーになっても再ログインした記録画面を閉じません()
    {
        var 前の一覧応答 = new TaskCompletionSource<ImmutableArray<TimeRecord>>();
        一覧の応答を保留する(前の一覧応答.Task);
        var tested = context.Render<Client.App>();
        var 前のログイン = ログインする(tested);
        tested.Find("button").Click();
        await ログインする(tested, "next-id-token");

        前の一覧応答.SetException(new AuthenticationRequiredException());
        await 前のログイン;

        tested.FindAll("[role='alert']").Should().BeEmpty();
        tested.Find(".record-button").HasAttribute("disabled").Should().BeFalse();
        tested.FindComponents<TimeRecorderView>().Should().ContainSingle();
        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>指定のトークンを認証結果として画面に通知し、ログイン処理の完了を待ちます。</summary>
    Task ログインする(IRenderedComponent<Client.App> tested, string token = "google-id-token") =>
        tested.InvokeAsync(() => google.NotifyCredentialAsync(token));

    /// <summary>初回の一覧取得に対して再ログインを要求する応答を設定します。</summary>
    void 一覧取得を認証エラーにする() => 一覧取得を失敗させる(new AuthenticationRequiredException());

    /// <summary>指定の例外で初回の一覧取得が失敗するように設定します。</summary>
    void 一覧取得を失敗させる(Exception error) =>
        service.Setup(it => it.GetTimeRecordsAsync()).ThrowsAsync(error);

    /// <summary>記録開始時にサービスが認証切れを通知するように設定します。</summary>
    void 開始を認証エラーにする() =>
        service.Setup(it => it.StartTimeRecordAsync()).ThrowsAsync(new AuthenticationRequiredException());

    /// <summary>進行中の記録を終了しようとしたときに認証切れを通知するように設定します。</summary>
    void 終了を認証エラーにする() =>
        service.Setup(it => it.EndTimeRecordAsync(記録)).ThrowsAsync(new AuthenticationRequiredException());

    /// <summary>一覧取得の完了をテストから制御し、応答待ちや遅れて届いた結果を再現します。</summary>
    void 一覧の応答を保留する(Task<ImmutableArray<TimeRecord>> response) =>
        service.Setup(it => it.GetTimeRecordsAsync()).Returns(response);

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
