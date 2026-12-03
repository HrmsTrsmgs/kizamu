using System.Security.Cryptography;
using AwesomeAssertions;
using Google.Apis.Auth;
using Microsoft.Extensions.Time.Testing;
using Kizamu.Domain;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.Backend.AspNetCore.TestSupport;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Authentication;

/// <summary>ID トークンの署名・発行元・対象アプリ・期限・本人識別子の扱いを検証します。</summary>
public sealed class GoogleIdTokenVerifierTests : IClassFixture<GoogleIdTokenVerifierTests.SigningKeyFixture>, IDisposable
{
    /// <summary>この検証器が参照する公開鍵と対になる、テスト用トークンの署名元です。</summary>
    readonly SigningKeyFixture googleTokens;
    /// <summary>外部通信の代わりに、テスト署名鍵に対応する公開鍵を提供します。</summary>
    readonly HttpClient publicKeyClient;
    /// <summary>テスト用アプリと公開鍵取得先を設定したトークン検証器です。</summary>
    readonly GoogleIdTokenVerifier tested;

    /// <summary>テストの署名鍵で発行したトークンを検証できるようにします。</summary>
    public GoogleIdTokenVerifierTests(SigningKeyFixture signingKey)
    {
        googleTokens = signingKey;
        publicKeyClient = signingKey.CreatePublicKeyClient();
        tested = new(GoogleIdTokenFixture.ClientId, publicKeyClient);
    }

    /// <summary>メールアドレスが変わっても、有効な二つのトークンの sub が同じなら同じ利用者になることを確かめます。</summary>
    [Theory]
    [InlineData("https://accounts.google.com")]
    [InlineData("accounts.google.com")]
    public async Task GoogleのIDトークンを更新してメールアドレスが変わっても同じsubを本人識別子として取得できます(string issuer)
    {
        var 初回トークン = CreateToken("google-user", issuer: issuer, email: "before@example.test");
        var 更新後トークン = CreateToken("google-user", issuer: issuer, email: "after@example.test");

        (await tested.VerifyAsync(初回トークン)).Should().Be(new User("google-user"));
        (await tested.VerifyAsync(更新後トークン)).Should().Be(new User("google-user"));
    }

    /// <summary>同一メールアドレスでも sub が異なる有効なトークンが別の利用者になることを確かめます。</summary>
    [Fact]
    public async Task GoogleのIDトークンのメールアドレスが同じでもsubが異なれば本人識別子も異なります()
    {
        const string 同じメールアドレス = "user@example.test";
        var 最初のトークン = CreateToken("first-user", email: 同じメールアドレス);
        var 別のトークン = CreateToken("second-user", email: 同じメールアドレス);

        (await tested.VerifyAsync(最初のトークン)).Should().Be(new User("first-user"));
        (await tested.VerifyAsync(別のトークン)).Should().Be(new User("second-user"));
    }

    /// <summary>別の鍵で署名したトークンからは利用者を取得できないことを確かめます。</summary>
    [Fact]
    public async Task Googleの公開鍵で署名を検証できないIDトークンからは本人識別子を取得できません()
    {
        using var attackerKey = RSA.Create(2048);

        (await tested.VerifyAsync(CreateToken("google-user", signingKey: attackerKey))).Should().BeNull();
    }

    /// <summary>Google 以外の発行元を名乗るトークンを受理しないことを確かめます。</summary>
    [Fact]
    public async Task 発行者がGoogle以外のIDトークンからは本人識別子を取得できません()
    {
        (await tested.VerifyAsync(CreateToken("google-user", issuer: "https://attacker.example.test"))).Should().BeNull();
    }

    /// <summary>対象アプリの識別子が一致しないトークンを受理しないことを確かめます。</summary>
    [Fact]
    public async Task 別のクライアント向けのGoogleのIDトークンからは本人識別子を取得できません()
    {
        (await tested.VerifyAsync(CreateToken("google-user", audience: "another-client"))).Should().BeNull();
    }

    /// <summary>期限切れの署名済みトークンから利用者を取得できないことを確かめます。</summary>
    [Fact]
    public async Task 有効期限を過ぎたGoogleのIDトークンからは本人識別子を取得できません()
    {
        (await tested.VerifyAsync(CreateToken("google-user", expired: true))).Should().BeNull();
    }

    /// <summary>sub を含まないトークンからは利用者を取得できないことを確かめます。</summary>
    [Fact]
    public async Task GoogleのIDトークンにsubがなければ本人識別子を取得できません()
    {
        (await tested.VerifyAsync(CreateToken(subject: null))).Should().BeNull();
    }

    /// <summary>数値や空文字列の sub を拒否し、空でない文字列の先頭ゼロや日付形式を保つことを確かめます。</summary>
    /// <param name="subject">トークンの sub に書き込む JSON 値。</param>
    /// <param name="expectedSubject">受理される文字列。拒否する場合は null。</param>
    [Theory]
    [InlineData(123, null)]
    [InlineData("", null)]
    [InlineData("00123", "00123")]
    [InlineData("2026-01-01T00:00:00Z", "2026-01-01T00:00:00Z")]
    public async Task Googleのsubが空でないJSON文字列のときだけ元の値を本人識別子として取得できます(
        object subject,
        string? expectedSubject)
    {
        (await tested.VerifyAsync(CreateToken(subject))).Should().Be(expectedSubject is null ? null : new User(expectedSubject));
    }

    /// <summary>JWT として解釈できない文字列からは利用者を取得できないことを確かめます。</summary>
    [Fact]
    public async Task JWT形式でない文字列をGoogleのIDトークンとして検証しても本人識別子を取得できません()
    {
        (await tested.VerifyAsync("not-a-jwt")).Should().BeNull();
    }

    /// <summary>署名検証済みのペイロードと時計を使い、有効期限の判定だけを検証します。</summary>
    public sealed class ExpirationTests
    {
        /// <summary>有効期限の直前にだけ本人を取得でき、期限と同時刻以降は取得できないことを確かめます。</summary>
        /// <param name="ticksFromExpiration">有効期限から検証時刻までの差を表す tick 数。</param>
        /// <param name="expectedSubject">受理される本人識別子。拒否する場合は null。</param>
        [Theory]
        [InlineData(-1, "google-user")]
        [InlineData(0, null)]
        [InlineData(1, null)]
        public async Task GoogleのIDトークンは有効期限に達するまで本人識別子を取得できます(
            long ticksFromExpiration,
            string? expectedSubject)
        {
            var 有効期限 = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
            var tested = ArrangeForGoogleのIDトークンは有効期限に達するまで本人識別子を取得できます(有効期限, 有効期限.AddTicks(ticksFromExpiration));

            (await tested.VerifyAsync("verified-token-placeholder")).Should().Be(expectedSubject is null ? null : new User(expectedSubject));
        }

        /// <summary>署名検証後の有効期限と時計を指定し、期限の境界だけを再現する検証器を作ります。</summary>
        static GoogleIdTokenVerifier ArrangeForGoogleのIDトークンは有効期限に達するまで本人識別子を取得できます(
            DateTimeOffset expiresAt,
            DateTimeOffset utcNow) =>
            new(
                verifySignedToken: _ => Task.FromResult(
                    new JsonWebToken.Payload
                    {
                        Subject = "google-user",
                        ExpirationTimeSeconds = expiresAt.ToUnixTimeSeconds()
                    }),
                timeProvider: new FakeTimeProvider(utcNow));

        /// <summary>署名検証の結果に有効期限が含まれないトークンを受理しないことを確かめます。</summary>
        [Fact]
        public async Task 検証結果に有効期限がない場合は本人識別子を取得できません()
        {
            var tested = ArrangeFor検証結果に有効期限がない場合は本人識別子を取得できません();

            (await tested.VerifyAsync("verified-token-placeholder")).Should().BeNull();
        }

        /// <summary>期限を持たない署名検証結果を返す検証器です。</summary>
        static GoogleIdTokenVerifier ArrangeFor検証結果に有効期限がない場合は本人識別子を取得できません() =>
            new(
                verifySignedToken: _ => Task.FromResult(new JsonWebToken.Payload { Subject = "google-user" }),
                timeProvider: new FakeTimeProvider());
    }

    /// <summary>sub・発行元・対象・有効期限・署名鍵を指定した組み合わせのテスト用 ID トークンを発行します。</summary>
    string CreateToken(
        object? subject,
        string issuer = GoogleIdTokenFixture.DefaultIssuer,
        string audience = GoogleIdTokenFixture.ClientId,
        string email = "user@example.test",
        bool expired = false,
        RSA? signingKey = null)
    {
        var now = DateTimeOffset.UtcNow;
        var payload = GoogleIdTokenFixture.CreateDefaultClaims(now, subject, expired ? now.AddHours(-1) : null);
        payload["iss"] = issuer;
        payload["aud"] = audience;
        payload["email"] = email;
        return googleTokens.CreateToken(payload, type: "JWT", signingKey: signingKey);
    }

    /// <summary>テスト用の公開鍵取得クライアントを解放します。</summary>
    public void Dispose() => publicKeyClient.Dispose();

    /// <summary>公開鍵キャッシュと整合するよう、同じ鍵をこのテストクラス内で共有します。</summary>
    public sealed class SigningKeyFixture() : GoogleIdTokenFixture("test-key") { }
}
