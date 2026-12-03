using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 記録開始APIのEndpointを構成します。
/// </summary>
static class StartTimeRecordEndpoint
{
    /// <summary>作業記録の経路グループに、認証した利用者の開始操作を追加します。</summary>
    extension(RouteGroupBuilder self)
    {
        /// <summary>
        /// 記録開始APIをグループへ登録します。
        /// </summary>
        internal void MapStartTimeRecordEndpoint()
        {
            self.MapPost(
                "/start",
                (HttpRequest request, AuthenticatedTimeRecordOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        request, authentication.ForTokenAsync,
                        operations => Results.Json(
                            TimeRecordResponseMapper.ToResponse(operations.Start()), statusCode: StatusCodes.Status201Created)));
        }
    }
}
