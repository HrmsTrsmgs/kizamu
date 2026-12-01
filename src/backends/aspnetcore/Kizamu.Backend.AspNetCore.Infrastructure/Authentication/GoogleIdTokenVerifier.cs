using Google.Apis.Auth;
using Google.Apis.Http;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

/// <summary>
/// Google IDトークンを検証し、本人を識別します。
/// </summary>
public sealed class GoogleIdTokenVerifier
{
    /// <summary>署名・発行元・対象アプリを検証したペイロードを取得します。テストでは時刻判定から独立して差し替えられます。</summary>
    readonly Func<string, Task<JsonWebToken.Payload>> verifySignedToken;
    /// <summary>検証済みペイロードの有効期限と比較する現在時刻の取得元です。</summary>
    readonly TimeProvider timeProvider;

    /// <summary>
    /// 対象アプリとGoogle公開鍵を取得するHTTP通信を指定します。
    /// </summary>
    /// <param name="clientId">このアプリのGoogleクライアントID。</param>
    /// <param name="publicKeyClient">公開鍵取得用のHTTPクライアント。所有権は呼び出し側にあります。</param>
    public GoogleIdTokenVerifier(string clientId, HttpClient publicKeyClient)
    {
        var options =
            new SignedTokenVerificationOptions()
            {
                TrustedAudiences = { clientId },
                TrustedIssuers = { "https://accounts.google.com", "accounts.google.com" },
                HttpClientFactory = new PublicKeyClientFactory(publicKeyClient)
            };
        verifySignedToken = async idToken => await JsonWebSignature.VerifySignedTokenAsync<GoogleIdentityPayload>(idToken, options);
        timeProvider = TimeProvider.System;
    }

    /// <summary>署名の検証結果と時計を個別に指定し、有効期限の境界を再現できるようにします。</summary>
    internal GoogleIdTokenVerifier(Func<string, Task<JsonWebToken.Payload>> verifySignedToken, TimeProvider timeProvider)
    {
        this.verifySignedToken = verifySignedToken;
        this.timeProvider = timeProvider;
    }

    /// <summary>
    /// 署名、Googleの発行元、対象アプリ、有効期限を検証します。
    /// </summary>
    /// <param name="idToken">Googleから取得したIDトークン。</param>
    /// <returns>検証済みのsubで識別した利用者。トークンやsubが無効な場合はnull。</returns>
    public async Task<User?> VerifyAsync(string idToken)
    {
        try
        {
            var payload = await verifySignedToken(idToken);
            if (payload.ExpirationTimeSeconds is not long expiresAt || timeProvider.GetUtcNow().ToUnixTimeSeconds() >= expiresAt)
                return null;

            return payload.Subject is { } subject ? new User(subject) : null;
        }
        catch (InvalidJwtException)
        {
            return null;
        }
    }

    /// <summary>Google の検証ライブラリに、呼び出し側が所有する公開鍵取得用クライアントを接続します。</summary>
    sealed class PublicKeyClientFactory(HttpClient client) : Google.Apis.Http.IHttpClientFactory
    {
        /// <summary>公開鍵取得だけを既存の HTTP クライアントへ中継するクライアントを返します。</summary>
        public ConfigurableHttpClient CreateHttpClient(CreateHttpClientArgs args) => new(new(new PublicKeyHandler(client)));
    }

    /// <summary>呼び出し側のクライアントへ公開鍵の取得を委ね、その所有権を呼び出し側に残します。</summary>
    sealed class PublicKeyHandler(HttpClient client) : HttpMessageHandler
    {
        /// <summary>検証ライブラリが指定した URI から、同じキャンセル条件で公開鍵を取得します。</summary>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            client.GetAsync(request.RequestUri, cancellationToken);
    }
}
