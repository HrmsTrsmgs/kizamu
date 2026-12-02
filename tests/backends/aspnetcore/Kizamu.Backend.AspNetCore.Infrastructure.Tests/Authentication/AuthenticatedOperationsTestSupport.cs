using Google.Apis.Auth;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Authentication;

/// <summary>対象のトークンで本人だけを確認できる認証済み操作のテスト用検証器を用意します。</summary>
static class AuthenticatedOperationsTestSupport
{
    /// <summary>指定したトークンのときだけ本人識別子を返す署名検証結果を用意します。</summary>
    internal static GoogleIdTokenVerifier CreateVerifier(string validToken, string subject) =>
        new(
            token => Task.FromResult(
                new JsonWebToken.Payload
                {
                    Subject = token == validToken ? subject : null,
                    ExpirationTimeSeconds = DateTimeOffset.MaxValue.ToUnixTimeSeconds()
                }),
            new FakeTimeProvider());
}
