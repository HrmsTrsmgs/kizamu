using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 作業記録一覧APIのEndpointを構成します。
/// </summary>
static class GetTimeRecordsEndpoint
{
    /// <summary>作業記録の経路グループに、認証した利用者の一覧取得を追加します。</summary>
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
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        request, authentication.ForTokenAsync,
                        operations =>
                            Results.Ok(
                                from record in operations.GetRecords()
                                select TimeRecordResponseMapper.ToListResponse(record))));
        }
    }
}
