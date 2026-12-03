using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

/// <summary>ID トークンを検証し、確認した本人に対応する業務操作を取得します。</summary>
static class AuthenticatedOperations
{
    /// <summary>有効な ID トークンから本人を特定し、その利用者用の操作を作成します。トークンが無効な場合は null を返し、検証や操作の生成で発生した例外は呼び出し元へ伝えます。</summary>
    internal static async Task<TOperations?> ForTokenAsync<TOperations>(
        string idToken, GoogleIdTokenVerifier verifier, Func<User, TOperations> createOperations)
        where TOperations : class
    {
        var user = await verifier.VerifyAsync(idToken);
        return user is null ? null : createOperations(user);
    }
}
