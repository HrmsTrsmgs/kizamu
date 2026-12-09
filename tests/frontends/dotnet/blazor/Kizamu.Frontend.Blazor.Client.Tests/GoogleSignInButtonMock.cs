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

    /// <summary>描画要求を正常に受け付け、テストから後で認証結果を通知できるボタンの代役を作成します。</summary>
    public GoogleSignInButtonMock() =>
        renderer.Setup(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()))
            .Callback<ElementReference, Func<string, Task>>((_, callback) => onCredential = callback)
            .Returns(Task.CompletedTask);

    /// <summary>ボタンの描画要求で指定の失敗が発生するように設定します。</summary>
    /// <param name="error">描画要求の失敗として通知する例外。</param>
    public void FailRender(Exception error) =>
        renderer.Setup(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()))
            .ThrowsAsync(error);

    /// <summary>テスト対象の依存先として渡す、描画要求を受け付けるインターフェースです。</summary>
    public IGoogleSignInButtonRenderer Object => renderer.Object;

    /// <summary>最新の描画時に登録された通知先に指定のIDトークンを渡し、画面の通知処理の完了を待ちます。</summary>
    /// <param name="token">最新の描画要求で登録された通知先へ渡すテスト用 ID トークン。</param>
    /// <returns>画面に通知した認証結果の処理が完了するタスク。</returns>
    /// <remarks>先にボタンの描画要求で通知先が登録されている必要があります。</remarks>
    public Task NotifyCredentialAsync(string token)
    {
        onCredential.Should().NotBeNull();
        return onCredential(token);
    }

    /// <summary>ボタン描画が期待した回数だけ要求されたことを確認します。</summary>
    /// <param name="times">テスト対象からボタンの描画が要求される回数。</param>
    public void ShouldHaveReceivedRenderRequest(Times times) =>
        renderer.Verify(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()), times);
}
