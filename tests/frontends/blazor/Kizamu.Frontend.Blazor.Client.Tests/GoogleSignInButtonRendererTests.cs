using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.JSInterop;

namespace Kizamu.Frontend.Blazor.Client.Tests;

public sealed class GoogleSignInButtonRendererTests
{
    const string ログインボタンを表示するJS関数 = "kizamuGoogleSignIn";
    readonly BunitJSInterop js = new();

    public GoogleSignInButtonRendererTests() =>
        js.SetupVoid(ログインボタンを表示するJS関数, _ => true).SetVoidResult();

    [Fact]
    public async Task Googleログインボタンの描画時に設定されたクライアントIDをJSに渡します()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Google:ClientId", "google-client")])
            .Build();
        using var tested = new Client.GoogleSignInButtonRenderer(js.JSRuntime, configuration);

        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);

        js.Invocations[ログインボタンを表示するJS関数][0].Arguments[1].Should().Be("google-client");
    }

    [Fact]
    public async Task ログインボタンを二度表示しても同じコールバック参照をJSに渡します()
    {
        using var tested = Googleログインを作る();

        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);
        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);

        コールバック参照(1).Should().BeSameAs(コールバック参照(0));
    }

    [Fact]
    public async Task ログインボタンの再表示後は最新の通知先に一回だけ結果を渡します()
    {
        using var tested = Googleログインを作る();
        List<string> 最初の通知 = [];
        List<string> 最新の通知 = [];

        await tested.RenderButtonAsync(default, 通知先(最初の通知));
        await tested.RenderButtonAsync(default, 通知先(最新の通知));
        await コールバック参照(1).Value.ReceiveCredentialAsync("google-id-token");

        最初の通知.Should().BeEmpty();
        最新の通知.Should().Equal("google-id-token");
    }

    [Fact]
    public void Googleログインを描画する前に破棄できます()
    {
        var tested = Googleログインを作る();

        var 破棄 = tested.Dispose;

        破棄.Should().NotThrow();
    }

    [Fact]
    public async Task Googleログインの破棄時にJSへ渡したコールバック参照を解放します()
    {
        var tested = Googleログインを作る();
        await tested.RenderButtonAsync(default, _ => Task.CompletedTask);
        var 参照 = コールバック参照(0);

        tested.Dispose();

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

        tested.Dispose();
        await 結果を通知する("google-id-token");

        通知.Should().BeEmpty();
    }

    [Fact]
    public async Task Googleログインの認証結果は通知先の処理が完了するまで待ちます()
    {
        using var tested = Googleログインを作る();
        var 通知完了 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await tested.RenderButtonAsync(default, _ => 通知完了.Task);

        var 通知 = コールバック参照(0).Value.ReceiveCredentialAsync("google-id-token");

        通知.IsCompleted.Should().BeFalse();
        通知完了.SetResult();
        await 通知;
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
        js.Invocations[ログインボタンを表示するJS関数][表示のインデックス].Arguments[2]
            .Should().BeOfType<DotNetObjectReference<Client.GoogleSignInButtonRenderer>>().Which;
}
