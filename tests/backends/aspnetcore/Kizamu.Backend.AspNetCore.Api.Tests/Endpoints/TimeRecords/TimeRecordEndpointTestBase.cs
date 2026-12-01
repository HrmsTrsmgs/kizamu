using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>作業記録とプロジェクトの HTTP テストに、時計、認証情報、利用者ごとの保存先を用意します。</summary>
public abstract class TimeRecordEndpointTestBase : IDisposable
{
    /// <summary>変更要求が同一オリジンから届いたことを示す Sec-Fetch-Site の値です。</summary>
    protected const string 同一オリジン = "same-origin";
    /// <summary>利用者を省略したとき、トークン発行と保存先取得の双方で使用する本人識別子です。</summary>
    const string 既定の利用者 = GoogleIdTokenFixture.DefaultSubject;

    /// <summary>作業の開始と終了を区別するための早い方の UTC 時刻です。</summary>
    protected static readonly DateTimeOffset 早い時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    /// <summary>終了要求の時刻や、開始順の異なる別の記録に使う UTC 時刻です。</summary>
    protected static readonly DateTimeOffset 遅い時刻 = new(2026, 8, 1, 11, 0, 0, TimeSpan.Zero);

    /// <summary>テストホストが受理する ID トークンの署名鍵です。テストコレクションが共有します。</summary>
    readonly SigningKeyFixture signingKey;
    /// <summary>外部へ通信せず、同じ署名鍵の公開部分を検証器に返すクライアントです。</summary>
    readonly HttpClient publicKeyClient;

    /// <summary>開始・終了要求時のサーバー時刻をケースごとに指定する時計です。</summary>
    protected FakeTimeProvider TimeProvider { get; }
    /// <summary>本番と同じ経路に、テストの時計と認証設定を組み合わせたホストです。</summary>
    protected WebApplicationFactory<Program> ConfiguredFactory { get; }
    /// <summary>認証ヘッダーや要求元をケースごとに変えて API へ要求を送るクライアントです。</summary>
    protected HttpClient Client { get; }

    /// <summary>共通の署名鍵とこのケースの時計を使って HTTP テストホストを初期化します。</summary>
    protected TimeRecordEndpointTestBase(WebApplicationFactory<Program> factory, SigningKeyFixture signingKey)
    {
        this.signingKey = signingKey;
        publicKeyClient = signingKey.CreatePublicKeyClient();
        TimeProvider = new FakeTimeProvider();
        ConfiguredFactory = CreateConfiguredFactory(factory);
        Client = ConfiguredFactory.CreateClient();
    }

    /// <summary>テストホストの時計、クライアント ID、公開鍵取得先をそろえ、再起動前後も同じ条件で検証できるようにします。</summary>
    protected WebApplicationFactory<Program> CreateConfiguredFactory(WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(
            builder => builder.UseSetting("GOOGLE_CLIENT_ID", GoogleIdTokenFixture.ClientId)
                .ConfigureServices(
                    services =>
                    {
                        services.AddSingleton<TimeProvider>(TimeProvider);
                        services.AddSingleton(publicKeyClient);
                    }));

    /// <summary>同一オリジンとみなさない Sec-Fetch-Site 値の集合です。null はヘッダーの欠落も検証します。</summary>
    public static TheoryData<string?> 同一オリジンを示さないヘッダー値 => ["same-site", "cross-site", "none", "unknown", (string?)null];

    /// <summary>テストホストが指定利用者に割り当てた保存先を取得します。</summary>
    protected ITimeRecordRepository 保存先(string user = 既定の利用者) =>
        ConfiguredFactory.Services.GetRequiredService<IUserTimeRecordRepositoryProvider>().For(new(user));

    /// <summary>指定した利用者の保存先に新しい識別子の記録を直接追加し、追加した記録を返します。</summary>
    protected TimeRecord 保存済みの記録を用意する(
        DateTimeOffset startedAt, DateTimeOffset? endedAt = null, string user = 既定の利用者)
    {
        var record = new TimeRecord(Guid.NewGuid(), startedAt, endedAt);
        保存先(user).Add(record);
        return record;
    }

    /// <summary>指定した利用者のトークンで一覧取得を要求します。</summary>
    protected Task<HttpResponseMessage> 認証済みの一覧要求を送る(string user = 既定の利用者) =>
        HTTP要求を送る(HttpMethod.Get, "/api/time-records", 認証情報を用意する(user));

    /// <summary>指定した本人識別子と有効期限を持つテスト用の署名済み Bearer トークンを用意します。</summary>
    protected AuthenticationHeaderValue 認証情報を用意する(string user = 既定の利用者, DateTimeOffset? expiresAt = null) =>
        new(
            "Bearer",
            signingKey.CreateToken(GoogleIdTokenFixture.CreateDefaultClaims(DateTimeOffset.UtcNow, user, expiresAt)));

    /// <summary>指定利用者の認証と同一オリジンの条件を満たす POST を送ります。</summary>
    protected Task<HttpResponseMessage> 同一オリジンの認証済みPOST要求を送る(
        string requestUri, string user = 既定の利用者) =>
        HTTP要求を送る(HttpMethod.Post, requestUri, 認証情報を用意する(user), 同一オリジン);

    /// <summary>認証・要求元を個別に指定して API へ要求し、呼び出し側で検査・破棄する応答を返します。</summary>
    protected async Task<HttpResponseMessage> HTTP要求を送る(
        HttpMethod method, string requestUri, AuthenticationHeaderValue? authorization,
        string? secFetchSite = null)
    {
        using var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Authorization = authorization;
        if (secFetchSite is not null)
            request.Headers.Add("Sec-Fetch-Site", secFetchSite);
        return await Client.SendAsync(request, CancellationToken);
    }

    /// <summary>終了前の記録を保存し、次の終了要求が指定時刻に処理されるよう時計を合わせます。</summary>
    protected TimeRecord 終了対象の記録を用意する(
        DateTimeOffset startedAt, DateTimeOffset endRequestedAt, string user = 既定の利用者)
    {
        var startedRecord = 保存済みの記録を用意する(startedAt, user: user);
        TimeProvider.SetUtcNow(endRequestedAt);
        return startedRecord;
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

    /// <summary>識別子と開始・終了時刻のすべてが JSON に含まれることを検査する応答型です。</summary>
    /// <param name="Id">作業記録の識別子。</param>
    /// <param name="StartedAt">記録の開始時刻。</param>
    /// <param name="EndedAt">終了時刻。記録中もキーは必須で、値が null になります。</param>
    protected sealed record TimeRecordResponse(
        [property: JsonRequired] Guid Id,
        [property: JsonRequired] DateTimeOffset StartedAt,
        [property: JsonRequired] DateTimeOffset? EndedAt);
}

/// <summary>検証器が公開鍵をキャッシュするため、関連する HTTP テストのホストと署名鍵をコレクションで共有します。</summary>
[CollectionDefinition]
public sealed class TimeRecordEndpointTestCollection :
    ICollectionFixture<WebApplicationFactory<Program>>, ICollectionFixture<TimeRecordEndpointTestBase.SigningKeyFixture>;
