using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 作業記録一覧APIのEndpointを構成します。
/// </summary>
static class GetTimeRecordsEndpoint
{
    extension(RouteGroupBuilder self)
    {
        /// <summary>
        /// 作業記録一覧APIをグループへ登録します。
        /// </summary>
        internal void MapGetTimeRecordsEndpoint()
        {
            self.MapGet(
                "",
                (HttpRequest request, AuthenticatedTimeRecordOperationsProvider authentication) =>
                    TimeRecordEndpointAuthentication.WithAuthenticatedRecordsAsync(
                        request, authentication,
                        operations =>
                            Results.Ok(
                                from record in operations.GetRecords()
                                select TimeRecordResponseMapper.ToResponse(record))));
        }
    }
}
