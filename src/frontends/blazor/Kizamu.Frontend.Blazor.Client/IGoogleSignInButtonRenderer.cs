namespace Kizamu.Frontend.Blazor.Client;

/// <summary>Googleログインボタンを表示し、認証結果を通知します。</summary>
public interface IGoogleSignInButtonRenderer
{
    /// <summary>指定した要素にボタンを表示し、取得したIDトークンを通知します。</summary>
    /// <param name="container">ボタンを表示する要素。</param>
    /// <param name="onCredential">取得したIDトークンを受け取る操作。</param>
    /// <returns>ボタンの描画の完了。</returns>
    Task RenderButtonAsync(Microsoft.AspNetCore.Components.ElementReference container, Func<string, Task> onCredential);
}
