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
    /// <summary>指定されたサービス応答を設定した後に描画し、ケース内で使い回す画面です。</summary>
    IRenderedComponent<Client.App> Tested => field ??= context.Render<Client.App>();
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
        一覧の応答を失敗させる(service, new AuthenticationRequiredException());

        await ログインする();

        Tested.WaitForAssertion(() => Tested.Find("[role='alert']").TextContent.Should().Be(案内));
        Tested.FindComponents<TimeRecorderView>().Should().BeEmpty();
        Tested.FindAll("[role='tablist']").Should().BeEmpty();
        Tested.FindAll("button").Should().BeEmpty();
        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>記録の開始で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます。</summary>
    [Fact]
    public async Task 記録の開始で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます()
    {
        await ArrangeFor記録の開始で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます();

        Tested.Find(".record-button").Click();

        Tested.WaitForAssertion(() => Tested.Find("[role='alert']").TextContent.Should().Be(案内));
        Tested.FindComponents<TimeRecorderView>().Should().BeEmpty();
        Tested.FindAll("[role='tablist']").Should().BeEmpty();
        Tested.FindAll("button").Should().BeEmpty();
        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>記録開始時にサービスが認証切れを通知するログイン済みの画面を用意します。</summary>
    async Task ArrangeFor記録の開始で認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます()
    {
        service.Setup(it => it.StartTimeRecordAsync()).ThrowsAsync(new AuthenticationRequiredException());
        await ログインする();
    }

    /// <summary>再ログインすると案内を消して新しい認証結果で空の記録画面を開きます。</summary>
    [Fact]
    public async Task 再ログインすると案内を消して新しい認証結果で空の記録画面を開きます()
    {
        await ArrangeFor再ログインすると案内を消して新しい認証結果で空の記録画面を開きます();
        Tested.Find(".record-button").TextContent.Should().Be("記録を終了");
        Tested.Find(".record-button").Click();
        Tested.WaitForAssertion(() => Tested.Find("[role='alert']").TextContent.Should().Be(案内));

        await ログインする("next-id-token");

        Tested.FindAll("[role='alert']").Should().BeEmpty();
        Tested.Find(".record-button").TextContent.Should().Be("記録を開始");
        Tested.Find(".record-button").HasAttribute("disabled").Should().BeFalse();
        Tested.Find(".records-list").Children.Should().BeEmpty();
        受け取ったトークン.Should().Equal("google-id-token", "next-id-token");
        次のサービス.ShouldHaveReceivedListRequest(Times.Once());
    }

    /// <summary>終了操作が認証切れを通知する、進行中の記録を持つログイン済みの画面を用意します。</summary>
    async Task ArrangeFor再ログインすると案内を消して新しい認証結果で空の記録画面を開きます()
    {
        一覧の応答を設定する(service, [記録]);
        service.Setup(it => it.EndTimeRecordAsync(記録)).ThrowsAsync(new AuthenticationRequiredException());
        await ログインする();
    }

    /// <summary>通常の通信失敗では未確認の案内とログアウト操作を維持します。</summary>
    [Fact]
    public async Task 通常の通信失敗では未確認の案内とログアウト操作を維持します()
    {
        一覧の応答を失敗させる(service, new HttpRequestException());

        await ログインする();

        Tested.Find("[role='alert']").TextContent.Should().Be("通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。");
        Tested.Find("button").TextContent.Should().Be("ログアウト");
        Tested.FindComponents<TimeRecorderView>().Should().ContainSingle();
        google.ShouldHaveReceivedRenderRequest(Times.Once());
    }

    /// <summary>前の画面の一覧が後から認証エラーになっても再ログインした記録画面を閉じません。</summary>
    [Fact]
    public async Task 前の画面の一覧が後から認証エラーになっても再ログインした記録画面を閉じません()
    {
        var 前の一覧応答 = Arrange一覧応答の保留(service);


        var 前のログイン = ログインする();
        Tested.Find("button").Click();
        await ログインする("next-id-token");

        前の一覧応答.SetException(new AuthenticationRequiredException());
        await 前のログイン;

        Tested.FindAll("[role='alert']").Should().BeEmpty();
        Tested.Find(".record-button").HasAttribute("disabled").Should().BeFalse();
        Tested.FindComponents<TimeRecorderView>().Should().ContainSingle();
        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>指定のトークンを認証結果として画面に通知し、ログイン処理の完了を待ちます。</summary>
    Task ログインする(string token = "google-id-token") =>
        Tested.InvokeAsync(() => google.NotifyCredentialAsync(token));

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
