using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Client.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.Authentication;

public sealed class AuthenticationControlsTests : IDisposable
{
    readonly BunitContext context = new();
    readonly GoogleSignInButtonMock google = new();

    public AuthenticationControlsTests()
    {
        context.Services.AddSingleton(google.Object);
    }

    [Fact]
    public void 未認証の表示を繰り返し描画してもGoogleボタンは一度だけ初期化します()
    {
        var tested = 認証欄を描画する();

        tested.Render();

        google.VerifyRendered(Times.Once());
    }

    [Fact]
    public async Task Googleボタンから受け取った認証結果を親へ通知します()
    {
        List<string> 受け取ったトークン = [];
        var tested = 認証欄を描画する(onCredential: 受け取ったトークン.Add);

        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));

        受け取ったトークン.Should().Equal("google-id-token");
    }

    [Fact]
    public void 認証済みになるとGoogleボタンの場所にログアウトボタンを表示します()
    {
        var tested = 認証欄を描画する();
        tested.FindAll("div > div").Should().ContainSingle();

        tested.Render(parameters => parameters.Add(it => it.IsSignedIn, true));

        tested.Find("div > button").TextContent.Should().Be("ログアウト");
        tested.FindAll("div > div").Should().BeEmpty();
    }

    [Fact]
    public void ログアウトを親へ通知し未認証に戻るとGoogleボタンを描画し直します()
    {
        var 通知回数 = 0;
        var tested = 認証欄を描画する(onSignOut: () => 通知回数++);
        tested.Render(parameters => parameters.Add(it => it.IsSignedIn, true));

        tested.Find("button").Click();
        tested.Render(parameters => parameters.Add(it => it.IsSignedIn, false));

        通知回数.Should().Be(1);
        google.VerifyRendered(Times.Exactly(2));
    }

    [Fact]
    public void 親から認証済みを解除されるとGoogleボタンを描画し直します()
    {
        var tested = 認証欄を描画する();
        tested.Render(parameters => parameters.Add(it => it.IsSignedIn, true));

        tested.Render(parameters => parameters.Add(it => it.IsSignedIn, false));

        google.VerifyRendered(Times.Exactly(2));
    }
    [Fact]
    public void Googleログインボタンの描画に失敗すると失敗とページ再読み込みを案内します()
    {
        var renderer = new Mock<IGoogleSignInButtonRenderer>();
        renderer.Setup(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()))
            .ThrowsAsync(new JSException("Google SDK unavailable"));
        context.Services.AddSingleton(renderer.Object);

        var tested = 認証欄を描画する();

        tested.Find("[role='alert']").TextContent.Should().Be("Googleのログインが利用できません。ページを再読み込みしてください。");
    }

    IRenderedComponent<AuthenticationControls> 認証欄を描画する(
        Action<string>? onCredential = null,
        Action? onSignOut = null) =>
        context.Render<AuthenticationControls>(
            parameters => parameters
                .Add(it => it.OnCredential, onCredential ?? (_ => { }))
                .Add(it => it.OnSignOut, onSignOut ?? (() => { })));

    public void Dispose() => context.Dispose();
}
