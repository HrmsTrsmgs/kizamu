using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

/// <summary>認証済み利用者のプロジェクト一覧を HTTP で取得する経路を定義します。</summary>
static class GetProjectsEndpoint
{
    /// <summary>プロジェクトの経路グループに一覧取得を追加します。</summary>
    extension(RouteGroupBuilder self)
    {
        /// <summary>グループのルートへの GET に、本人のプロジェクト名を JSON 配列で返します。</summary>
        internal void MapGetProjectsEndpoint()
        {
            self.MapGet(
                "/",
                (HttpRequest httpRequest, AuthenticatedProjectOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        httpRequest, authentication.ForTokenAsync,
                        operations =>
                            Results.Json(
                                (from project in operations.GetProjects()
                                 select ProjectResponseMapper.ToResponse(project)).ToArray())));
        }
    }
}
