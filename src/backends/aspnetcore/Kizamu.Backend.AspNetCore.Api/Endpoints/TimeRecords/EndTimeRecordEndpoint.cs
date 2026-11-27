using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 記録終了APIのEndpointを構成します。
/// </summary>
static class EndTimeRecordEndpoint
{
    extension(RouteGroupBuilder self)
    {
        /// <summary>
        /// 記録終了APIをグループへ登録します。
        /// </summary>
        internal void MapEndTimeRecordEndpoint()
        {
            self.MapPost(
                "/api/time-records/{id:guid}/end",
                (Guid id, HttpRequest request, AuthenticatedTimeRecordOperationsProvider authentication) =>
                    TimeRecordEndpointAuthentication.WithAuthenticatedRecordsAsync(
                        request, authentication,
                        operations =>
                        {
                            try
                            {
                                return Results.Ok(TimeRecordResponseMapper.ToResponse(operations.End(id)));
                            }
                            catch (TimeRecordNotFoundException)
                            {
                                return Results.NotFound();
                            }
                            catch (TimeRecordAlreadyEndedException)
                            {
                                return Results.Conflict();
                            }
                        }));
        }
    }
}
