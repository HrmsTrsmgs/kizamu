using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

using TimeRecords = global::Kizamu.Backend.AspNetCore.Application.TimeRecords.TimeRecords;

/// <summary>GoogleのIDトークンを検証し、本人の記録操作を取得します。</summary>
/// <param name="verifier">IDトークンの検証器。</param>
/// <param name="timeRecords">利用者ごとの記録操作を提供するサービス。</param>
public sealed class AuthenticatedTimeRecords(GoogleIdTokenVerifier verifier, TimeRecordService timeRecords)
{
    /// <summary>検証に成功した利用者の記録操作を取得します。</summary>
    /// <param name="idToken">Googleから取得したIDトークン。</param>
    /// <returns>本人の記録操作。トークンが無効な場合はnull。</returns>
    public async Task<TimeRecords?> ForTokenAsync(string idToken)
    {
        var user = await verifier.VerifyAsync(idToken);
        return user is null ? null : timeRecords.For(user);
    }
}
