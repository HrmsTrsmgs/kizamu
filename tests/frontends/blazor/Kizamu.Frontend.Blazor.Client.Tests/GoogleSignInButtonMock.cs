using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

/// <summary>実際のGoogleログインを行わず、テストからボタン描画の確認と認証結果の通知を行います。</summary>
sealed class GoogleSignInButtonMock
{
    /// <summary>描画要求を記録し、テスト用の認証結果を返すためのモックです。</summary>
    readonly Mock<IGoogleSignInButtonRenderer> renderer = new();
    /// <summary>最新の描画要求が渡したIDトークンの通知先です。</summary>
    Func<string, Task>? onCredential;

    /// <summary>描画要求が渡した通知先を保存し、後から認証結果を通知できるようにします。</summary>
    public GoogleSignInButtonMock() =>
        renderer.Setup(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()))
            .Callback<ElementReference, Func<string, Task>>((_, callback) => onCredential = callback)
            .Returns(Task.CompletedTask);

    /// <summary>ボタンの描画要求で指定の失敗が発生するように設定します。</summary>
    public void FailRender(Exception error) =>
        renderer.Setup(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()))
            .ThrowsAsync(error);

    /// <summary>テスト対象の依存先として渡す、描画要求を受け付けるインターフェースです。</summary>
    public IGoogleSignInButtonRenderer Object => renderer.Object;

    /// <summary>保存した通知先に指定のIDトークンを渡し、画面の通知処理が完了するまで待ちます。</summary>
    public Task NotifyCredentialAsync(string token)
    {
        onCredential.Should().NotBeNull();
        return onCredential(token);
    }

    /// <summary>ボタン描画が期待した回数だけ要求されたことを確認します。</summary>
    public void ShouldHaveReceivedRenderRequest(Times times) =>
        renderer.Verify(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()), times);
}
