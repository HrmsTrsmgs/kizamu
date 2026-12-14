using Kizamu.Api.Contracts;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

/// <summary>プロジェクト名変更APIのEndpointを構成します。</summary>
static class RenameProjectEndpoint
{
    /// <summary>プロジェクトの経路グループに名前変更を追加します。</summary>
    /// <param name="self">プロジェクト名変更の経路を追加するグループ。</param>
    extension(RouteGroupBuilder self)
    {
        /// <summary>認証済みの利用者が保存済みプロジェクトの名前を変更し、未登録ならHTTP 404で応答するPATCH経路を追加します。</summary>
        internal void MapRenameProjectEndpoint()
        {
            self.MapPatch(
                "/{id}",
                (string id, ProjectRegistrationRequest request, HttpRequest httpRequest, AuthenticatedProjectOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        httpRequest, authentication.ForTokenAsync,
                        operations =>
                        {
                            if (!operations.GetProjects().Any(project => project.Id == id))
                            {
                                return Results.NotFound();
                            }

                            operations.Rename(id, request.Name);
                            return Results.NoContent();
                        }));
        }
    }
}
