using Google.Apis.Auth;
using Google.Apis.Http;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

/// <summary>
/// Google IDトークンを検証し、本人を識別します。
/// </summary>
public sealed class GoogleIdTokenVerifier
{
    /// <summary>IDトークンの署名・発行元・対象アプリを検証したペイロードの取得処理です。</summary>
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

    /// <summary>署名検証処理と現在時刻の取得元を指定して検証器を作成します。</summary>
    /// <param name="verifySignedToken">署名の検証を行い、その結果のペイロードを取得する処理。</param>
    /// <param name="timeProvider">トークンの有効期限と比較する現在時刻の取得元。</param>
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
    /// <param name="client">呼び出し側が所有する公開鍵取得用HTTPクライアント。</param>
    sealed class PublicKeyClientFactory(HttpClient client) : Google.Apis.Http.IHttpClientFactory
    {
        /// <summary>公開鍵取得に使用するクライアントを生成します。取得元として指定したクライアントの所有権は変更しません。</summary>
        /// <param name="args">要求されたクライアントの生成条件。条件にかかわらず同じ取得元を使用します。</param>
        /// <returns>公開鍵取得用のクライアント。元のクライアントの所有権は移転しません。</returns>
        public ConfigurableHttpClient CreateHttpClient(CreateHttpClientArgs args) => new(new(new PublicKeyHandler(client)));
    }

    /// <summary>呼び出し側のクライアントへ公開鍵の取得を委ね、その所有権を呼び出し側に残します。</summary>
    /// <param name="client">公開鍵取得を委ねる既存のHTTPクライアント。</param>
    sealed class PublicKeyHandler(HttpClient client) : HttpMessageHandler
    {
        /// <summary>検証ライブラリが指定した URI から、同じキャンセル条件で公開鍵を取得します。</summary>
        /// <param name="request">検証ライブラリが公開鍵取得先のURIを指定したHTTP要求。</param>
        /// <param name="cancellationToken">検証側から公開鍵取得を取り消すために渡されたトークン。</param>
        /// <returns>公開鍵取得先から返されたHTTP応答。</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            client.GetAsync(request.RequestUri, cancellationToken);
    }
}
