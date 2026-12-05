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
    /// <summary>最新の描画時に登録された通知先。破棄後の認証結果を無視するため、解放時に解除します。</summary>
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

    /// <summary>Googleから受け取ったIDトークンを通知します。</summary>
    /// <param name="credential">GoogleのIDトークン。</param>
    /// <returns>認証結果の通知の完了。</returns>
    [JSInvokable]
    public Task ReceiveCredentialAsync(string credential) => onCredential?.Invoke(credential) ?? Task.CompletedTask;

    /// <summary>認証結果の通知先を解除し、描画で取得した .NET 参照と JavaScript モジュールを解放します。</summary>
    /// <returns>モジュールの解放が終わった時点で完了するタスク。</returns>
    public async ValueTask DisposeAsync()
    {
        onCredential = null;
        reference?.Dispose();
        if (module is not null)
            await module.DisposeAsync();
    }
}
