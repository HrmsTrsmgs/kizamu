using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Kizamu.Frontend.Blazor.Client;

/// <summary>Google Identity Servicesのログインボタンを表示します。</summary>
public sealed class GoogleSignInButtonRenderer(
    IJSRuntime js,
    IConfiguration configuration)
    : IGoogleSignInButtonRenderer, IAsyncDisposable
{
    IJSObjectReference? module;
    DotNetObjectReference<GoogleSignInButtonRenderer>? reference;
    Func<string, Task>? onCredential;

    /// <inheritdoc />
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

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        onCredential = null;
        reference?.Dispose();
        if (module is not null)
            await module.DisposeAsync();
    }
}
