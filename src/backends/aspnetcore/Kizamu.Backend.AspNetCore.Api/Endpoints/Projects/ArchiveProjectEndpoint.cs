using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

/// <summary>プロジェクトのアーカイブ要求を受け付けるEndpointを構成します。</summary>
static class ArchiveProjectEndpoint
{
    /// <summary>プロジェクトの経路グループにアーカイブ要求を追加します。</summary>
    /// <param name="self">アーカイブ経路を追加するグループ。</param>
    extension(RouteGroupBuilder self)
    {
        /// <summary>認証済み利用者のアーカイブ要求にHTTP 204で応答し、本人の保存先に対象がない場合はHTTP 404で応答するPOST経路を追加します。</summary>
        internal void MapArchiveProjectEndpoint()
        {
            self.MapPost(
                "/{id}/archive",
                (string id, HttpRequest httpRequest, AuthenticatedProjectOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        httpRequest, authentication.ForTokenAsync,
                        operations =>
                        {
                            try
                            {
                                operations.Archive(id);
                                return Results.NoContent();
                            }
                            catch (ProjectNotFoundException)
                            {
                                return Results.NotFound();
                            }
                        }));
        }
    }
}
