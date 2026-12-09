using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 作業記録一覧APIのEndpointを構成します。
/// </summary>
static class GetTimeRecordsEndpoint
{
    /// <summary>作業記録の経路グループに、認証した利用者の一覧取得を追加します。</summary>
    /// <param name="self">作業記録一覧取得の経路を登録するグループ。</param>
    extension(RouteGroupBuilder self)
    {
        /// <summary>
        /// 認証済み利用者の作業記録一覧を返すGET経路をグループに追加します。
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
