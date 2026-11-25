using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 作業記録一覧APIのEndpointを構成します。
/// </summary>
static class GetTimeRecordsEndpoint
{
    extension(WebApplication self)
    {
        /// <summary>
        /// 作業記録一覧APIをアプリケーションへ登録します。
        /// </summary>
        internal void MapGetTimeRecordsEndpoint()
        {
            self.MapGet(
                "/api/time-records",
                async (HttpRequest request, AuthenticatedTimeRecords authentication) =>
                {
                    var userTimeRecords = await TimeRecordAuthentication.GetUserTimeRecordsAsync(request, authentication);
                    if (userTimeRecords is null) return Results.Unauthorized();

                    var records =
                        from record in userTimeRecords.GetRecords()
                        select TimeRecordResponseMapper.ToResponse(record);
                    return Results.Ok(records);
                });
        }
    }
}
