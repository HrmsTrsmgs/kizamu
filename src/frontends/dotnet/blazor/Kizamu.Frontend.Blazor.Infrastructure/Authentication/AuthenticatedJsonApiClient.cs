using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Kizamu.Frontend.Blazor.Presentation.Authentication;

namespace Kizamu.Frontend.Blazor.Infrastructure.Authentication;

/// <summary>ログイン中の利用者のAPI要求にBearer認証を付け、認証切れを画面へ伝えます。</summary>
static class AuthenticatedJsonApiClient
{
    /// <summary>認証付きの要求を送り、成功応答を指定の型情報で読み取ります。401は再ログインの要求に変換します。</summary>
    /// <typeparam name="T">成功応答の JSON から読み取る型。</typeparam>
    /// <param name="client">APIと同じオリジンを基底URIとするHTTPクライアント。</param>
    /// <param name="token">ログインした利用者のAPI認証情報。</param>
    /// <param name="request">認証情報を追加して送信するHTTP要求。要求の破棄は呼び出し側が行います。</param>
    /// <param name="jsonTypeInfo">成功応答のデシリアライズに使用する型情報。</param>
    /// <returns>指定した型情報で読み取った値。応答はこの処理で破棄します。</returns>
    /// <exception cref="JsonException">成功応答のJSONが不正、またはnullの場合。</exception>
    /// <exception cref="AuthenticationRequiredException">利用者の認証情報が受理されず、HTTP 401が返った場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または401以外の失敗ステータスが返った場合。</exception>
    internal static async Task<T> SendAsync<T>(
        HttpClient client, string token, HttpRequestMessage request, JsonTypeInfo<T> jsonTypeInfo)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new AuthenticationRequiredException();
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync(jsonTypeInfo)
            ?? throw new JsonException("HTTP応答のJSONがnullです。");
    }
}
