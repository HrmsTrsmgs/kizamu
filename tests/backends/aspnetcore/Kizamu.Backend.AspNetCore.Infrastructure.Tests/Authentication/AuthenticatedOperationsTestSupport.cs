using Google.Apis.Auth;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Authentication;

/// <summary>対象のトークンで本人だけを確認できる認証済み操作のテスト用検証器を用意します。</summary>
static class AuthenticatedOperationsTestSupport
{
    /// <summary>指定したテスト用トークンでのみ本人確認に成功する検証器を用意します。</summary>
    /// <param name="validToken">本人確認が成功する場合のテスト用トークン。</param>
    /// <param name="subject">本人確認の結果に用意する利用者識別子。</param>
    /// <returns>指定したテスト用の認証結果を返す検証器。</returns>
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
