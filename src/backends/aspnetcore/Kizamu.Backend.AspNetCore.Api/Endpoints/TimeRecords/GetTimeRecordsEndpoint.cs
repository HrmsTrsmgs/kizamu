using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;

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
                async (HttpRequest request, TimeRecordService timeRecords, GoogleIdTokenVerifier verifier) =>
                {
                    var user = await TimeRecordAuthentication.GetUserAsync(request, verifier);
                    if (user is null) return Results.Unauthorized();

                    var records =
                        from record in timeRecords.For(user).List()
                        select TimeRecordResponseMapper.ToResponse(record);
                    return Results.Ok(records);
                });
        }
    }
}
