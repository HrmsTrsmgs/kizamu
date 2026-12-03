using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Client.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.Authentication;

/// <summary>ログイン状態に応じたボタンの描画と、親への認証・ログアウト通知を検証します。</summary>
public sealed class AuthenticationControlsTests : IDisposable
{
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>JavaScriptを起動せずに描画要求と認証結果の通知を扱うボタンの代役です。</summary>
    readonly GoogleSignInButtonMock google = new();
    /// <summary>認証欄から親に通知されたIDトークンです。</summary>
    readonly List<string> 受け取ったトークン = [];
    /// <summary>認証欄から親に通知されたログアウトの回数です。</summary>
    int ログアウト通知回数;

    /// <summary>テストから認証結果を返せるボタン描画の代役を登録します。</summary>
    public AuthenticationControlsTests()
    {
        context.Services.AddSingleton(google.Object);
    }

    /// <summary>未認証の表示を繰り返し描画してもGoogleボタンは一度だけ初期化します。</summary>
    [Fact]
    public void 未認証の表示を繰り返し描画してもGoogleボタンは一度だけ初期化します()
    {
        var tested = Arrange認証欄();

        tested.Render();

        google.ShouldHaveReceivedRenderRequest(Times.Once());
    }

    /// <summary>Googleボタンから受け取った認証結果を親へ通知します。</summary>
    [Fact]
    public async Task Googleボタンから受け取った認証結果を親へ通知します()
    {
        var tested = Arrange認証欄();

        await tested.InvokeAsync(() => google.NotifyCredentialAsync("google-id-token"));

        受け取ったトークン.Should().Equal("google-id-token");
    }

    /// <summary>認証済みになるとGoogleボタンの場所にログアウトボタンを表示します。</summary>
    [Fact]
    public void 認証済みになるとGoogleボタンの場所にログアウトボタンを表示します()
    {
        var tested = Arrange認証欄();
        tested.FindAll("div > div").Should().ContainSingle();

        tested.Render(parameters => parameters.Add(it => it.IsSignedIn, true));

        tested.Find("div > button").TextContent.Should().Be("ログアウト");
        tested.FindAll("div > div").Should().BeEmpty();
    }

    /// <summary>ログアウトを親へ通知し未認証に戻るとGoogleボタンを描画し直します。</summary>
    [Fact]
    public void ログアウトを親へ通知し未認証に戻るとGoogleボタンを描画し直します()
    {
        var tested = Arrangeログイン済み認証欄();

        tested.Find("button").Click();
        tested.Render(parameters => parameters.Add(it => it.IsSignedIn, false));

        ログアウト通知回数.Should().Be(1);
        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>親から認証済みを解除されるとGoogleボタンを描画し直します。</summary>
    [Fact]
    public void 親から認証済みを解除されるとGoogleボタンを描画し直します()
    {
        var tested = Arrangeログイン済み認証欄();

        tested.Render(parameters => parameters.Add(it => it.IsSignedIn, false));

        google.ShouldHaveReceivedRenderRequest(Times.Exactly(2));
    }

    /// <summary>Googleログインボタンの描画失敗時に再読み込みを案内することを確認します。</summary>
    [Fact]
    public void Googleログインボタンの描画に失敗すると失敗とページ再読み込みを案内します()
    {
        var tested =
            ArrangeForGoogleログインボタンの描画に失敗すると失敗とページ再読み込みを案内します(
                new JSException("Google SDK unavailable"));

        tested.Find("[role='alert']").TextContent.Should().Be("Googleのログインが利用できません。ページを再読み込みしてください。");
    }


    /// <summary>ボタンの描画に指定の失敗が発生する認証欄を用意します。</summary>
    IRenderedComponent<AuthenticationControls> ArrangeForGoogleログインボタンの描画に失敗すると失敗とページ再読み込みを案内します(Exception failure)
    {
        google.FailRender(failure);
        return Arrange認証欄();
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>親への認証・ログアウト通知を記録する未ログインの認証欄を描画します。</summary>
    IRenderedComponent<AuthenticationControls> Arrange認証欄() =>
        context.Render<AuthenticationControls>(
            parameters => parameters
                .Add(it => it.OnCredential, 受け取ったトークン.Add)
                .Add(it => it.OnSignOut, () => ログアウト通知回数++));

    /// <summary>Googleボタンを一度描画した後に、認証済みへ移行した認証欄を用意します。</summary>
    IRenderedComponent<AuthenticationControls> Arrangeログイン済み認証欄()
    {
        var rendered = Arrange認証欄();
        rendered.Render(parameters => parameters.Add(it => it.IsSignedIn, true));
        return rendered;
    }
}
