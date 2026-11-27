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
                (HttpRequest request, AuthenticatedTimeRecordOperationsProvider authentication) =>
                    TimeRecordEndpointAuthentication.WithAuthenticatedRecordsAsync(
                        request, authentication,
                        operations => Results.Json(
                            TimeRecordResponseMapper.ToResponse(operations.Start()), statusCode: StatusCodes.Status201Created)));
        }
    }
}
