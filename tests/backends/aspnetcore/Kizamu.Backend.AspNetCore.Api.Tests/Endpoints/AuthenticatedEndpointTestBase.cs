using System.Net.Http.Headers;
using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>認証済みの利用者として API へ要求するためのテストホストと HTTP クライアントを用意します。</summary>
public abstract class AuthenticatedEndpointTestBase : IDisposable
{
    /// <summary>同一オリジンから届いたことを示す Sec-Fetch-Site の値です。</summary>
    protected const string 同一オリジン = "same-origin";
    /// <summary>トークン発行と保存先取得の双方で、利用者を省略したときに使う本人識別子です。</summary>
    protected const string 既定の利用者 = GoogleIdTokenFixture.DefaultSubject;

    /// <summary>テストコレクションで共有する ID トークンの署名鍵です。</summary>
    readonly SigningKeyFixture signingKey;
    /// <summary>外部へ通信せず、同じ署名鍵の公開部分を検証器に返すクライアントです。</summary>
    readonly HttpClient publicKeyClient;
    /// <summary>機能固有のテスト用サービスを、ホストの再構成時にも適用する設定です。</summary>
    readonly Action<IServiceCollection>? configureServices;

    /// <summary>本番と同じ経路にテスト用の認証設定と機能固有の設定を組み合わせたホストです。</summary>
    protected WebApplicationFactory<Program> ConfiguredFactory { get; }
    /// <summary>認証ヘッダーや要求元をケースごとに変えて API へ要求を送るクライアントです。</summary>
    protected HttpClient Client { get; }

    /// <summary>共通の署名鍵と必要なサービス設定を使って HTTP テストホストを初期化します。</summary>
    /// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
    /// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
    /// <param name="configureServices">テストホストに追加・差し替えする機能固有のサービス設定。不要なら null。</param>
    protected AuthenticatedEndpointTestBase(
        WebApplicationFactory<Program> factory,
        SigningKeyFixture signingKey,
        Action<IServiceCollection>? configureServices = null)
    {
        this.signingKey = signingKey;
        this.configureServices = configureServices;
        publicKeyClient = signingKey.CreatePublicKeyClient();
        ConfiguredFactory = CreateConfiguredFactory(factory);
        Client = ConfiguredFactory.CreateClient();
    }

    /// <summary>共有フィクスチャの認証情報を受け付け、機能固有の設定も利用できる派生テストホストのファクトリーを作ります。</summary>
    /// <param name="factory">派生テストホストを構成する元のファクトリー。</param>
    /// <returns>テスト用認証設定と機能固有の設定を適用したファクトリー。呼び出し側で破棄します。</returns>
    protected WebApplicationFactory<Program> CreateConfiguredFactory(WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(
            builder => builder.UseSetting("GOOGLE_CLIENT_ID", GoogleIdTokenFixture.ClientId)
                .ConfigureServices(
                    services =>
                    {
                        services.AddSingleton(publicKeyClient);
                        configureServices?.Invoke(services);
                    }));

    /// <summary>同一オリジンとみなさない Sec-Fetch-Site 値の集合です。null はヘッダーの欠落も検証します。</summary>
    public static TheoryData<string?> 同一オリジンを示さないヘッダー値 => ["same-site", "cross-site", "none", "unknown", (string?)null];

    /// <summary>指定した本人識別子と有効期限を持つテスト用の署名済み Bearer トークンを用意します。</summary>
    /// <param name="user">認証時に本人として識別させる利用者識別子。省略時は既定の利用者。</param>
    /// <param name="expiresAt">トークンの有効期限。null の場合は既定の有効期限を使います。</param>
    /// <returns>指定条件のトークンを含む Authorization ヘッダー値。</returns>
    protected AuthenticationHeaderValue 認証情報を用意する(string user = 既定の利用者, DateTimeOffset? expiresAt = null) =>
        new(
            "Bearer",
            signingKey.CreateToken(GoogleIdTokenFixture.CreateDefaultClaims(DateTimeOffset.UtcNow, user, expiresAt)));

    /// <summary>指定利用者の認証と同一オリジンの条件を満たす POST を送ります。</summary>
    /// <param name="requestUri">POST する API の相対要求 URI。</param>
    /// <param name="user">認証情報に指定する利用者識別子。省略時は既定の利用者。</param>
    /// <returns>HTTP 応答を返すタスク。応答の破棄は呼び出し側が行います。</returns>
    protected Task<HttpResponseMessage> 同一オリジンの認証済みPOST要求を送る(
        string requestUri, string user = 既定の利用者) =>
        HTTP要求を送る(HttpMethod.Post, requestUri, 認証情報を用意する(user), 同一オリジン);

    /// <summary>認証・要求元・本文を指定して API へ要求し、呼び出し側で検査・破棄する応答を返します。</summary>
    /// <param name="method">送信する HTTP メソッド。</param>
    /// <param name="requestUri">テストホスト内の要求先 URI。</param>
    /// <param name="authorization">要求に設定する認証ヘッダー。null の場合は認証情報を省きます。</param>
    /// <param name="secFetchSite">Sec-Fetch-Site の値。null の場合はヘッダーを省きます。</param>
    /// <param name="content">送信する要求本文。null の場合は本文なしで送ります。指定した本文はこの処理が要求とともに破棄します。</param>
    /// <param name="client">呼び出し側で管理するクライアント。省略時はこのテストの既定のクライアントを使います。</param>
    /// <returns>HTTP 応答を返すタスク。応答の破棄は呼び出し側が行います。</returns>
    protected async Task<HttpResponseMessage> HTTP要求を送る(
        HttpMethod method, string requestUri, AuthenticationHeaderValue? authorization,
        string? secFetchSite = null, HttpContent? content = null, HttpClient? client = null)
    {
        using var request = new HttpRequestMessage(method, requestUri) { Content = content };
        request.Headers.Authorization = authorization;
        if (secFetchSite is not null)
            request.Headers.Add("Sec-Fetch-Site", secFetchSite);
        return await (client ?? Client).SendAsync(request, CancellationToken);
    }

    /// <summary>このケースの API クライアントとホスト、公開鍵取得用クライアントを解放します。</summary>
    public void Dispose()
    {
        Client.Dispose();
        ConfiguredFactory.Dispose();
        publicKeyClient.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>API のトークン検証に使う公開鍵とテスト用署名鍵を、テストクラス間で共有します。</summary>
    public sealed class SigningKeyFixture() : GoogleIdTokenFixture("endpoint-test-key") { }
}

/// <summary>認証付きHTTPテストで、共通のホストと一貫した認証用の鍵を共有するテストコレクションです。</summary>
[CollectionDefinition]
public sealed class AuthenticatedEndpointTestCollection :
    ICollectionFixture<WebApplicationFactory<Program>>, ICollectionFixture<AuthenticatedEndpointTestBase.SigningKeyFixture>;
