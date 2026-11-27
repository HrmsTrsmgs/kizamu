using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Health;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

using static TimeRecords.TimeRecordGatewayMocks;

public sealed class GoogleSignInFlowTests : IDisposable
{
    readonly BunitContext context = new();
    readonly Mock<Client.IGoogleSignInButtonRenderer> google = new();
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    readonly HttpClient client;
    Action<string>? onCredential;

    public GoogleSignInFlowTests()
    {
        handler.RespondWithJson<TimeRecordResponse[]>([]);
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        context.Services.AddSingleton(client);
        Googleの認証コールバックを受け取るよう設定する();
        context.Services.AddSingleton(google.Object);
        context.Services.AddSingleton(
            new HealthStatusViewModel(HealthGatewayMocks.CreateWithResponse(Task.FromResult(true))));
        context.Services.AddRecordingViewSession();
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public async Task Googleのログイン結果を受け取ると記録画面を表示します()
    {
        var tested = context.Render<Client.App>();

        await tested.InvokeAsync(() => Googleの認証結果を通知する("google-id-token"));

        tested.WaitForAssertion(() =>
        {
            var ボタンの表示名 =
                from button in tested.FindAll(".recorder-panel button")
                select button.TextContent;
            ボタンの表示名.Should().Contain("記録を開始");
        });
    }

    [Fact]
    public async Task Googleの認証コールバックで受け取ったIDトークンを記録サービスの生成処理に渡します()
    {
        string? 記録通信に渡されたトークン = null;
        var tested = 記録サービスの生成を差し替えて画面を表示する(token => 記録通信に渡されたトークン = token);

        await tested.InvokeAsync(() => Googleの認証結果を通知する("google-id-token"));

        記録通信に渡されたトークン.Should().Be("google-id-token");
    }

    [Fact]
    public async Task Google認証後の初回一覧取得では受け取ったIDトークンをBearer認証で送ります()
    {
        var tested = context.Render<Client.App>();

        await tested.InvokeAsync(() => Googleの認証結果を通知する("google-id-token"));

        tested.WaitForAssertion(() =>
        {
            handler.VerifyRequest(HttpMethod.Get, "/api/time-records", "Bearer google-id-token", Times.Once());
        });
    }

    [Fact]
    public async Task ログアウトするとGoogleのログインボタンを再描画します()
    {
        var tested = context.Render<Client.App>();
        await tested.InvokeAsync(() => Googleの認証結果を通知する("google-id-token"));
        Googleボタンの描画回数を確認する(Times.Once());

        tested.FindAll("button").Single(button => button.TextContent == "ログアウト").Click();

        tested.WaitForAssertion(() => Googleボタンの描画回数を確認する(Times.Exactly(2)));
    }

    [Fact]
    public void 初期認証済み表示に一時的に切り替えて元に戻してもGoogleボタンを再初期化しません()
    {
        var tested = context.Render<Client.App>();
        var 初期の記録画面 = new TimeRecorderViewModel(一覧を返す記録サービスを用意する([]).Object);
        Googleボタンの描画回数を確認する(Times.Once());

        tested.Render(parameters => parameters.Add(it => it.InitialTimeRecorder, 初期の記録画面));
        tested.FindAll(".recorder-panel").Should().ContainSingle();
        tested.Render(parameters => parameters.Add(it => it.InitialTimeRecorder, null));

        tested.FindAll(".recorder-panel").Should().BeEmpty();
        Googleボタンの描画回数を確認する(Times.Once());
    }

    IRenderedComponent<Client.App> 記録サービスの生成を差し替えて画面を表示する(Action<string> トークンを記録する) =>
        context.Render<Client.App>(
            parameters => parameters.Add(
                it => it.CreateTimeRecords,
                token =>
                {
                    トークンを記録する(token);
                    return 一覧を返す記録サービスを用意する([]).Object;
                }));

    public void Dispose()
    {
        context.Dispose();
        client.Dispose();
    }

    void Googleの認証コールバックを受け取るよう設定する() =>
        google.Setup(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Action<string>>()))
            .Callback<ElementReference, Action<string>>((_, callback) => onCredential = callback)
            .Returns(Task.CompletedTask);

    void Googleの認証結果を通知する(string token)
    {
        onCredential.Should().NotBeNull();
        onCredential(token);
    }

    void Googleボタンの描画回数を確認する(Times times) =>
        google.Verify(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Action<string>>()), times);
}
