namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;

/// <summary>Bearer トークンを受け取る経路で、利用者の認証と業務操作の呼び出し順を統一します。</summary>
static class EndpointAuthentication
{
    /// <summary>認証に成功した利用者の操作を実行し、有効な認証情報がなければ401を返します。</summary>
    internal static Task<IResult> WithAuthenticatedOperationsAsync<TOperations>(
        HttpRequest request, Func<string, Task<TOperations?>> authenticate, Func<TOperations, IResult> operation)
        where TOperations : class
        => WithAuthenticatedOperationsAsync(request, authenticate, operations => Task.FromResult(operation(operations)));

    /// <summary>認証に成功した利用者の非同期操作を実行し、有効な認証情報がなければ401を返します。</summary>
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
