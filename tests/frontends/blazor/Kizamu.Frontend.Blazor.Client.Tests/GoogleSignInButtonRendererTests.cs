using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.JSInterop;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

/// <summary>JavaScriptに渡す設定、認証結果の転送、再描画・破棄に伴う参照の寿命を検証します。</summary>
public sealed class GoogleSignInButtonRendererTests
{
    /// <summary>ログインボタン描画時のモジュール読み込み先と照合する相対パスです。</summary>
    const string ログインボタンのモジュール = "./google-sign-in.js";
    /// <summary>描画時にJavaScriptへ渡る関数名と引数を確認するための呼び出し名です。</summary>
    const string ログインボタンを表示するJS関数 = "renderGoogleSignInButton";
    /// <summary>モジュールの読み込みを記録し、実ブラウザーを使わず描画呼び出しを検査します。</summary>
    readonly BunitJSInterop js = new();
    /// <summary>ボタン用モジュールに渡された引数と呼び出しの履歴を保持します。</summary>
    readonly BunitJSModuleInterop module;

    /// <summary>描画モジュールをテスト用に置き換え、JavaScriptの描画呼び出しが完了する応答を設定します。</summary>
    public GoogleSignInButtonRendererTests()
    {
        module = js.SetupModule(ログインボタンのモジュール);
        module.SetupVoid(ログインボタンを表示するJS関数, _ => true).SetVoidResult();
    }

    /// <summary>Googleログインボタンの描画時に設定されたクライアントIDをJSに渡します。</summary>
    [Fact]
    public async Task Googleログインボタンの描画時に設定されたクライアントIDをJSに渡します()
    {
        var configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection([new("Google:ClientId", "google-client")])
                .Build();
        await using var tested = new Client.GoogleSignInButtonRenderer(js.JSRuntime, configuration);

        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);

        module.Invocations[ログインボタンを表示するJS関数][0].Arguments[1].Should().Be("google-client");
    }

    /// <summary>ログインボタンを二度表示しても同じコールバック参照をJSに渡します。</summary>
    [Fact]
    public async Task ログインボタンを二度表示しても同じコールバック参照をJSに渡します()
    {
        await using var tested = Googleログインを作る();

        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);
        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);

        コールバック参照(1).Should().BeSameAs(コールバック参照(0));
    }

    /// <summary>ログインボタンの再表示後は最新の通知先に一回だけ結果を渡します。</summary>
    [Fact]
    public async Task ログインボタンの再表示後は最新の通知先に一回だけ結果を渡します()
    {
        await using var tested = Googleログインを作る();
        List<string> 最初の通知 = [];
        List<string> 最新の通知 = [];

        await tested.RenderButtonAsync(default, 通知先(最初の通知));
        await tested.RenderButtonAsync(default, 通知先(最新の通知));
        await コールバック参照(1).Value.ReceiveCredentialAsync("google-id-token");

        最初の通知.Should().BeEmpty();
        最新の通知.Should().Equal("google-id-token");
    }

    /// <summary>Googleログインを描画する前に破棄できます。</summary>
    [Fact]
    public async Task Googleログインを描画する前に破棄できます()
    {
        var tested = Googleログインを作る();

        var 破棄 = async () => await tested.DisposeAsync();

        await 破棄.Should().NotThrowAsync();
    }

    /// <summary>ログインボタンを再表示しても描画モジュールの読み込みは一度だけです。</summary>
    [Fact]
    public async Task ログインボタンを再表示しても描画モジュールの読み込みは一度だけです()
    {
        await using var tested = Googleログインを作る();

        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);
        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);

        js.Invocations["import"].Should().ContainSingle().Which.Arguments.Should().Equal(ログインボタンのモジュール);
    }

    /// <summary>Googleログインの破棄時に描画モジュールの参照を解放します。</summary>
    [Fact]
    public async Task Googleログインの破棄時に描画モジュールの参照を解放します()
    {
        var (tested, moduleReference) = await 描画済みのGoogleログインを用意する();

        await tested.DisposeAsync();

        moduleReference.ShouldHaveBeenDisposed(Times.Once());
    }

    /// <summary>Googleログインの破棄時にJSへ渡したコールバック参照を解放します。</summary>
    [Fact]
    public async Task Googleログインの破棄時にJSへ渡したコールバック参照を解放します()
    {
        var tested = Googleログインを作る();
        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);
        var 参照 = コールバック参照(0);

        await tested.DisposeAsync();

        var 参照を開く = () => 参照.Value;
        参照を開く.Should().Throw<ObjectDisposedException>();
    }

    /// <summary>Googleログインの破棄後に届いた結果は以前の通知先へ渡しません。</summary>
    [Fact]
    public async Task Googleログインの破棄後に届いた結果は以前の通知先へ渡しません()
    {
        var tested = Googleログインを作る();
        List<string> 通知 = [];
        await tested.RenderButtonAsync(default, 通知先(通知));
        var 結果を通知する = コールバック参照(0).Value.ReceiveCredentialAsync;

        await tested.DisposeAsync();
        await 結果を通知する("google-id-token");

        通知.Should().BeEmpty();
    }

    /// <summary>Googleログインの認証結果は通知先の処理が完了するまで待ちます。</summary>
    [Fact]
    public async Task Googleログインの認証結果は通知先の処理が完了するまで待ちます()
    {
        await using var tested = Googleログインを作る();
        var 通知完了 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await tested.RenderButtonAsync(default, _ => 通知完了.Task);

        var 通知 = コールバック参照(0).Value.ReceiveCredentialAsync("google-id-token");

        通知.IsCompleted.Should().BeFalse();
        通知完了.SetResult();
        await 通知;
    }

    /// <summary>描画後の破棄を検証できるよう、描画を実行したレンダラーとそのモジュールを返します。</summary>
    static async Task<(Client.GoogleSignInButtonRenderer Renderer, Mock<IJSObjectReference> Module)> 描画済みのGoogleログインを用意する()
    {
        var runtime = new Mock<IJSRuntime>();
        var moduleReference = new Mock<IJSObjectReference>();
#pragma warning disable BL0016 // MoqのSetup式ではJavaScriptは実行されません。
        runtime.Setup(it => it.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]>()))
            .ReturnsAsync(moduleReference.Object);
#pragma warning restore BL0016
        var renderer = new Client.GoogleSignInButtonRenderer(runtime.Object, new ConfigurationBuilder().Build());
        await renderer.RenderButtonAsync(default, _ => Task.CompletedTask);
        return (renderer, moduleReference);
    }

    /// <summary>通知されたトークンを到着順に指定のリストへ保存するコールバックを作ります。</summary>
    static Func<string, Task> 通知先(List<string> 通知) =>
        token =>
        {
            通知.Add(token);
            return Task.CompletedTask;
        };

    /// <summary>テストのクライアントIDとJavaScriptの代役を使うレンダラーを作ります。</summary>
    Client.GoogleSignInButtonRenderer Googleログインを作る() =>
        new(js.JSRuntime, new ConfigurationBuilder().Build());

    /// <summary>対象の描画呼び出しでJavaScriptに渡された.NET参照を取り出します。</summary>
    DotNetObjectReference<Client.GoogleSignInButtonRenderer> コールバック参照(int 表示のインデックス) =>
        module.Invocations[ログインボタンを表示するJS関数][表示のインデックス].Arguments[2]
            .Should().BeOfType<DotNetObjectReference<Client.GoogleSignInButtonRenderer>>().Which;
}

/// <summary>描画用JavaScriptモジュールの破棄回数を確認するための検証を提供します。</summary>
file static class JSObjectReferenceAssertions
{
    /// <summary>レンダラーが読み込んだモジュール参照について、破棄が呼ばれた回数を確認します。</summary>
    extension(Mock<IJSObjectReference> self)
    {
        /// <summary>モジュールの解放が期待回数呼び出されたことを検証します。</summary>
        public void ShouldHaveBeenDisposed(Times times) =>
            self.Verify(it => it.DisposeAsync(), times);
    }
}
