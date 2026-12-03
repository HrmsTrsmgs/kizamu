using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Kizamu.Backend.AspNetCore.TestSupport;

/// <summary>公開鍵キャッシュと両立するよう、テストクラス内で同じ署名鍵を使います。</summary>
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
    public HttpClient CreatePublicKeyClient() => new(new PublicKeyHandler(key, keyId));

    /// <summary>テスト用の鍵 ID と指定されたクレームで ID トークンを作ります。</summary>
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

    /// <summary>公開鍵取得の通信だけを差し替え、署名の検証自体は実際の検証器に任せます。</summary>
    sealed class PublicKeyHandler(RSA key, string keyId) : HttpMessageHandler
    {
        /// <summary>対応する公開鍵の識別子と RSA の公開パラメーターを含む鍵セットを返します。</summary>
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
