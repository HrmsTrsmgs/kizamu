using AwesomeAssertions;
using Google.Apis.Auth;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Authentication;

/// <summary>署名検証済みのペイロードと時計を使い、有効期限の判定だけを検証します。</summary>
public sealed class GoogleIdTokenVerifierExpirationTests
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
        var tested = 有効期限と現在時刻を指定した検証器を用意する(有効期限, 有効期限.AddTicks(ticksFromExpiration));

        (await tested.VerifyAsync("verified-token-placeholder")).Should().Be(expectedSubject is null ? null : new User(expectedSubject));
    }

    /// <summary>署名検証の結果に有効期限が含まれないトークンを受理しないことを確かめます。</summary>
    [Fact]
    public async Task 検証結果に有効期限がない場合は本人識別子を取得できません()
    {
        var tested =
            new GoogleIdTokenVerifier(
                verifySignedToken: _ => Task.FromResult(new JsonWebToken.Payload { Subject = "google-user" }),
                timeProvider: new FakeTimeProvider());

        (await tested.VerifyAsync("verified-token-placeholder")).Should().BeNull();
    }

    /// <summary>署名検証後の有効期限と時計を指定し、期限の境界だけを再現する検証器を作ります。</summary>
    static GoogleIdTokenVerifier 有効期限と現在時刻を指定した検証器を用意する(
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
}
