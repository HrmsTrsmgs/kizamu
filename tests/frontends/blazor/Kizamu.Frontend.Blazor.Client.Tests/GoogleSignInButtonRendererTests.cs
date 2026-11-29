using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.JSInterop;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

public sealed class GoogleSignInButtonRendererTests
{
    const string ログインボタンのモジュール = "./google-sign-in.js";
    const string ログインボタンを表示するJS関数 = "renderGoogleSignInButton";
    readonly BunitJSInterop js = new();
    readonly BunitJSModuleInterop module;

    public GoogleSignInButtonRendererTests()
    {
        module = js.SetupModule(ログインボタンのモジュール);
        module.SetupVoid(ログインボタンを表示するJS関数, _ => true).SetVoidResult();
    }

    [Fact]
    public async Task Googleログインボタンの描画時に設定されたクライアントIDをJSに渡します()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Google:ClientId", "google-client")])
            .Build();
        await using var tested = new Client.GoogleSignInButtonRenderer(js.JSRuntime, configuration);

        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);

        module.Invocations[ログインボタンを表示するJS関数][0].Arguments[1].Should().Be("google-client");
    }

    [Fact]
    public async Task ログインボタンを二度表示しても同じコールバック参照をJSに渡します()
    {
        await using var tested = Googleログインを作る();

        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);
        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);

        コールバック参照(1).Should().BeSameAs(コールバック参照(0));
    }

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

    [Fact]
    public async Task Googleログインを描画する前に破棄できます()
    {
        var tested = Googleログインを作る();

        var 破棄 = async () => await tested.DisposeAsync();

        await 破棄.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ログインボタンを再表示しても描画モジュールの読み込みは一度だけです()
    {
        await using var tested = Googleログインを作る();

        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);
        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);

        js.Invocations["import"].Should().ContainSingle().Which.Arguments.Should().Equal(ログインボタンのモジュール);
    }

    [Fact]
    public async Task Googleログインの破棄時に描画モジュールの参照を解放します()
    {
        var (tested, moduleReference) = await 描画済みのGoogleログインを用意する();

        await tested.DisposeAsync();

        moduleReference.ShouldHaveBeenDisposed(Times.Once());
    }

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

    static Func<string, Task> 通知先(List<string> 通知) =>
        token =>
        {
            通知.Add(token);
            return Task.CompletedTask;
        };

    Client.GoogleSignInButtonRenderer Googleログインを作る() =>
        new(js.JSRuntime, new ConfigurationBuilder().Build());

    DotNetObjectReference<Client.GoogleSignInButtonRenderer> コールバック参照(int 表示のインデックス) =>
        module.Invocations[ログインボタンを表示するJS関数][表示のインデックス].Arguments[2]
            .Should().BeOfType<DotNetObjectReference<Client.GoogleSignInButtonRenderer>>().Which;
}

file static class JSObjectReferenceAssertions
{
    extension(Mock<IJSObjectReference> self)
    {
        /// <summary>モジュールの解放が期待回数呼び出されたことを検証します。</summary>
        public void ShouldHaveBeenDisposed(Times times) =>
            self.Verify(it => it.DisposeAsync(), times);
    }
}
