using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Kizamu.Frontend.Blazor.Client;

/// <summary>Google のログインボタンを描画し、認証結果を直近の描画で登録した通知先へ渡します。</summary>
/// <param name="js">ボタンを描画する JavaScript モジュールの呼び出し先。</param>
/// <param name="configuration">Google のクライアント ID を読み取るアプリケーション設定。</param>
public sealed class GoogleSignInButtonRenderer(
    IJSRuntime js,
    IConfiguration configuration)
    : IGoogleSignInButtonRenderer, IAsyncDisposable
{
    /// <summary>再描画時も使うJavaScriptモジュールの参照。描画を終了するときに解放します。</summary>
    IJSObjectReference? module;
    /// <summary>Googleの認証結果を受け取るためにJavaScriptへ渡す同一の.NET参照です。</summary>
    DotNetObjectReference<GoogleSignInButtonRenderer>? reference;
    /// <summary>最新の描画時に登録された認証結果の通知先。未登録または破棄済みならnullです。</summary>
    Func<string, Task>? onCredential;

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "BL0016",
        Justification = "WebAssembly専用の描画処理です。描画に失敗した場合はBlazorの描画境界へ例外を伝えます。")]
    public async Task RenderButtonAsync(ElementReference container, Func<string, Task> onCredential)
    {
        this.onCredential = onCredential;
        reference ??= DotNetObjectReference.Create(this);
        module ??= await js.InvokeAsync<IJSObjectReference>("import", "./google-sign-in.js");
        await module.InvokeVoidAsync("renderGoogleSignInButton", container, configuration["Google:ClientId"] ?? "", reference);
    }

    /// <summary>Googleから受け取ったIDトークンを最新の描画で登録された通知先へ通知します。</summary>
    /// <param name="credential">GoogleのIDトークン。</param>
    /// <returns>認証結果の通知の完了。通知先が未登録または解放済みなら、何も通知せず完了します。</returns>
    [JSInvokable]
    public Task ReceiveCredentialAsync(string credential) => onCredential?.Invoke(credential) ?? Task.CompletedTask;

    /// <summary>描画時に登録したコールバック参照と描画用のリソースを解放します。破棄後に届いた認証結果は通知しません。</summary>
    /// <returns>描画用リソースの解放が終わった時点で完了する非同期処理。</returns>
    public async ValueTask DisposeAsync()
    {
        onCredential = null;
        reference?.Dispose();
        if (module is not null)
            await module.DisposeAsync();
    }
}
