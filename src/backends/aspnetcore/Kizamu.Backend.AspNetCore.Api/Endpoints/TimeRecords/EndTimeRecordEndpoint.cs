using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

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
            self.MapPost("/api/time-records/{id:guid}/end", async (Guid id, HttpRequest request, TimeRecordService timeRecords, GoogleIdTokenVerifier verifier) =>
            {
                var user = await TimeRecordAuthentication.GetUserAsync(request, verifier);
                if (user is null) return Results.Unauthorized();

                try
                {
                    return Results.Ok(TimeRecordResponseMapper.ToResponse(timeRecords.For(user).End(id)));
                }
                catch (TimeRecordNotFoundException)
                {
                    return Results.NotFound();
                }
            });
        }
    }
}
