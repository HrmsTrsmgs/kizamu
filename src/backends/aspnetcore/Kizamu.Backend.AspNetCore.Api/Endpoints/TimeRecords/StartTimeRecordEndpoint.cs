using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 記録開始APIのEndpointを構成します。
/// </summary>
static class StartTimeRecordEndpoint
{
    extension(RouteGroupBuilder self)
    {
        /// <summary>
        /// 記録開始APIをグループへ登録します。
        /// </summary>
        internal void MapStartTimeRecordEndpoint()
        {
            self.MapPost(
                "/api/time-records/start",
                async (HttpRequest request, AuthenticatedTimeRecords authentication) =>
                {
                    var userTimeRecords = await TimeRecordAuthentication.GetUserTimeRecordsAsync(request, authentication);
                    if (userTimeRecords is null) return Results.Unauthorized();

                    var record = userTimeRecords.Start();
                    return Results.Json(TimeRecordResponseMapper.ToResponse(record), statusCode: StatusCodes.Status201Created);
                });
        }
    }
}
