using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Kizamu.Backend.AspNetCore.TestSupport;

/// <summary>IDトークン検証テスト用の認証情報と対応する公開鍵応答を共有して提供するフィクスチャです。</summary>
/// <param name="keyId">テスト用署名鍵の識別子。</param>
public abstract class GoogleIdTokenFixture(string keyId) : IDisposable
{
    /// <summary>テスト用の対象アプリの識別子です。</summary>
    public const string ClientId = "kizamu-client";

    /// <summary>テスト用の既定の発行元です。</summary>
    public const string DefaultIssuer = "https://accounts.google.com";

    /// <summary>テスト用の既定の利用者識別子です。</summary>
    public const string DefaultSubject = "google-user";

    /// <summary>クラス内で共有するテスト用 RSA 鍵です。トークンの署名と公開鍵応答の両方に使います。</summary>
    readonly RSA key = RSA.Create(2048);

    /// <summary>テストで共用する発行情報と有効期間のクレームを用意します。</summary>
    /// <param name="now">発行時刻と既定の有効期限を算出する基準時刻。</param>
    /// <param name="subject">テスト用の利用者識別子。nullの場合はsubを含めません。</param>
    /// <param name="expiresAt">指定された有効期限。未指定の場合は基準時刻の1時間後です。</param>
    /// <returns>指定された利用者識別子と期限、およびテスト用の既定の発行情報を持つクレーム辞書。個別ケースで追加・変更できます。</returns>
    public static Dictionary<string, object> CreateDefaultClaims(
        DateTimeOffset now, object? subject, DateTimeOffset? expiresAt = null)
    {
        var claims =
            new Dictionary<string, object>
            {
                ["iss"] = DefaultIssuer,
                ["aud"] = ClientId,
                ["iat"] = now.AddHours(-2).ToUnixTimeSeconds(),
                ["exp"] = (expiresAt ?? now.AddHours(1)).ToUnixTimeSeconds()
            };
        if (subject is not null)
            claims["sub"] = subject;
        return claims;
    }

    /// <summary>テスト用の公開鍵を返す HTTP クライアントを作ります。</summary>
    /// <returns>テスト用の公開鍵応答を返すクライアント。使用後は呼び出し側で破棄します。</returns>
    public HttpClient CreatePublicKeyClient() => new(new PublicKeyHandler(key, keyId));

    /// <summary>テスト用の鍵 ID と指定されたクレームで ID トークンを作ります。</summary>
    /// <typeparam name="TClaims">テスト用のクレームをシリアライズする際に使う型。</typeparam>
    /// <param name="claims">検証対象にするテスト用のクレーム。</param>
    /// <param name="type">トークンのヘッダーに指定する種類。null なら種類を含めません。</param>
    /// <param name="signingKey">テストで使用する署名鍵。null ならフィクスチャの共有鍵を使います。</param>
    /// <returns>トークン検証の入力として用いるテスト用の文字列。</returns>
    public string CreateToken<TClaims>(TClaims claims, string? type = null, RSA? signingKey = null)
    {
        var header =
            type is null
                ? JsonSerializer.SerializeToUtf8Bytes(new { alg = "RS256", kid = keyId })
                : JsonSerializer.SerializeToUtf8Bytes(new { alg = "RS256", kid = keyId, typ = type });
        var content = $"{Base64Url.EncodeToString(header)}.{Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(claims))}";
        var signature = (signingKey ?? key).SignData(Encoding.ASCII.GetBytes(content), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{content}.{Base64Url.EncodeToString(signature)}";
    }

    /// <summary>テストクラスで共用した署名鍵のリソースを解放します。</summary>
    public void Dispose()
    {
        key.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>外部通信せず、フィクスチャで用意した公開鍵を返すテスト用の応答元です。</summary>
    /// <param name="key">応答に含める公開鍵の取得元となるテスト用の鍵。</param>
    /// <param name="keyId">公開鍵応答に含める鍵の識別子。</param>
    sealed class PublicKeyHandler(RSA key, string keyId) : HttpMessageHandler
    {
        /// <summary>対応する公開鍵の識別子と RSA の公開パラメーターを含む鍵セットを返します。</summary>
        /// <param name="request">クライアントから受けた公開鍵取得要求。この代役は内容によらず用意した鍵を返します。</param>
        /// <param name="cancellationToken">クライアントから受け取るキャンセル通知。この代役の応答は即座に完成します。</param>
        /// <returns>テスト用の公開鍵セットを JSON に含む正常な HTTP 応答を返す完了済みタスク。</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var parameters = key.ExportParameters(false);
            var jwks =
                JsonSerializer.Serialize(
                    new
                    {
                        keys =
                            new[]
                            {
                                new
                                {
                                    kty = "RSA",
                                    alg = "RS256",
                                    use = "sig",
                                    kid = keyId,
                                    n = Base64Url.EncodeToString(parameters.Modulus),
                                    e = Base64Url.EncodeToString(parameters.Exponent)
                                }
                            }
                    });
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(jwks, Encoding.UTF8, "application/json")
                });
        }
    }
}
