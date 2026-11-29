using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

static class TimeRecordEndpointAuthentication
{
    /// <summary>認証に成功した利用者の記録を操作し、有効な認証情報がなければ401を返します。</summary>
    internal static async Task<IResult> WithAuthenticatedRecordsAsync(
        HttpRequest request, AuthenticatedTimeRecordOperationsProvider authentication, Func<TimeRecordOperations, IResult> operation)
    {
        const string bearerPrefix = "Bearer ";
        var authorization = request.Headers.Authorization.ToString();
        var operations =
            authorization.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase)
                ? await authentication.ForTokenAsync(authorization[bearerPrefix.Length..])
                : null;
        return operations is null ? Results.Unauthorized() : operation(operations);
    }
}
