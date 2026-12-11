using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

/// <summary>認証済み利用者のプロジェクト一覧を HTTP で取得する経路を定義します。</summary>
static class GetProjectsEndpoint
{
    /// <summary>プロジェクトの経路グループに一覧取得を追加します。</summary>
    /// <param name="self">プロジェクト一覧取得の経路を登録するグループ。</param>
    extension(RouteGroupBuilder self)
    {
        /// <summary>グループのルートに、本人のプロジェクト名と保存済み識別子の一覧をJSON配列で返すGET経路を登録します。</summary>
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
