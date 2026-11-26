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
                (HttpRequest request, AuthenticatedTimeRecords authentication) =>
                    TimeRecordAuthentication.WithAuthenticatedRecordsAsync(
                        request, authentication,
                        operations =>
                        {
                            var records =
                                from record in operations.GetRecords()
                                select TimeRecordResponseMapper.ToResponse(record);
                            return Results.Ok(records);
                        }));
        }
    }
}
