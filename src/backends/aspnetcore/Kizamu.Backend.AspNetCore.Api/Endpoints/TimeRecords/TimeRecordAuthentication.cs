using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

using TimeRecords = global::Kizamu.Backend.AspNetCore.Application.TimeRecords.TimeRecords;

static class TimeRecordAuthentication
{
    internal static Task<TimeRecords?> GetUserTimeRecordsAsync(HttpRequest request, AuthenticatedTimeRecords authentication)
    {
        var authorization = request.Headers.Authorization.ToString();
        return authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? authentication.ForTokenAsync(authorization[7..])
            : Task.FromResult<TimeRecords?>(null);
    }
}
