using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Users;

/// <summary>認証済み利用者の本人情報を取得する経路を定義します。</summary>
static class GetMeEndpoint
{
    /// <summary>本人情報の経路グループに取得操作を登録します。</summary>
    /// <param name="self">本人情報を取得する経路グループ。</param>
    extension(RouteGroupBuilder self)
    {
        /// <summary>本人のプロジェクト一覧を含む本人情報を返すGET経路を登録します。</summary>
        internal void MapGetMeEndpoint()
        {
            self.MapGet(
                "/",
                (HttpRequest httpRequest, AuthenticatedProjectOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        httpRequest, authentication.ForTokenAsync,
                        operations => Results.Json(new
                        {
                            projects = (from project in operations.GetProjects() select ProjectResponseMapper.ToResponse(project)).ToArray()
                        })));
        }
    }
}
