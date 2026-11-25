using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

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
            self.MapPost("/api/time-records/start", async (HttpRequest request, TimeRecordService timeRecords, GoogleIdTokenVerifier verifier) =>
            {
                var user = await TimeRecordAuthentication.GetUserAsync(request, verifier);
                if (user is null) return Results.Unauthorized();

                var record = timeRecords.For(user).Start();
                return Results.Json(TimeRecordResponseMapper.ToResponse(record), statusCode: StatusCodes.Status201Created);
            });
        }
    }
}
