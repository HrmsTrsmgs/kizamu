using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

static class TimeRecordAuthentication
{
    internal static Task<UserTimeRecords?> GetUserTimeRecordsAsync(HttpRequest request, AuthenticatedTimeRecords authentication)
    {
        var authorization = request.Headers.Authorization.ToString();
        return authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? authentication.ForTokenAsync(authorization[7..])
            : Task.FromResult<UserTimeRecords?>(null);
    }
}
