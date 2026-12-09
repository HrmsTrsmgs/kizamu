namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;

/// <summary>認証が必要なHTTP APIで、本人に対応する業務操作を利用できるようにします。</summary>
static class EndpointAuthentication
{
    /// <summary>認証に成功した利用者の操作を実行し、有効な認証情報がなければ401を返します。</summary>
    /// <typeparam name="TOperations">認証済みの利用者に提供する業務操作の型。</typeparam>
    /// <param name="request">認証情報を含むHTTP要求。</param>
    /// <param name="authenticate">認証情報を検証し、本人の業務操作を取得する処理。認証できない場合はnullを返します。</param>
    /// <param name="operation">認証成功時に本人の業務操作を使ってHTTP応答を作る処理。</param>
    /// <returns>業務操作の応答、または認証情報が無効な場合のHTTP 401。</returns>
    internal static Task<IResult> WithAuthenticatedOperationsAsync<TOperations>(
        HttpRequest request, Func<string, Task<TOperations?>> authenticate, Func<TOperations, IResult> operation)
        where TOperations : class
        => WithAuthenticatedOperationsAsync(request, authenticate, operations => Task.FromResult(operation(operations)));

    /// <summary>認証に成功した利用者の非同期操作を実行し、有効な認証情報がなければ401を返します。</summary>
    /// <typeparam name="TOperations">認証済みの利用者に提供する業務操作の型。</typeparam>
    /// <param name="request">認証情報を含むHTTP要求。</param>
    /// <param name="authenticate">認証情報を検証し、本人の業務操作を取得する処理。認証できない場合はnullを返します。</param>
    /// <param name="operation">認証成功時に本人の業務操作を使ってHTTP応答を非同期に作る処理。</param>
    /// <returns>業務操作の応答、または認証情報が無効な場合のHTTP 401。</returns>
    internal static async Task<IResult> WithAuthenticatedOperationsAsync<TOperations>(
        HttpRequest request, Func<string, Task<TOperations?>> authenticate, Func<TOperations, Task<IResult>> operation)
        where TOperations : class
    {
        const string bearerPrefix = "Bearer ";
        var authorization = request.Headers.Authorization.ToString();
        var operations =
            authorization.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase)
                ? await authenticate(authorization[bearerPrefix.Length..])
                : null;
        return operations is null ? Results.Unauthorized() : await operation(operations);
    }
}
