using Kizamu.Api.Contracts;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

/// <summary>プロジェクト登録APIのEndpointを構成します。</summary>
static class RegisterProjectEndpoint
{
    /// <summary>プロジェクトの経路グループに新規登録を追加します。</summary>
    /// <param name="self">プロジェクト登録の経路を追加するグループ。</param>
    extension(RouteGroupBuilder self)
    {
        /// <summary>認証済みの利用者が名前を指定してプロジェクトを登録し、HTTP 201で登録結果を受け取るPOST経路を追加します。</summary>
        internal void MapRegisterProjectEndpoint()
        {
            self.MapPost(
                "/",
                (ProjectRegistrationRequest request, HttpRequest httpRequest, AuthenticatedProjectOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        httpRequest, authentication.ForTokenAsync,
                        operations =>
                            Results.Json(
                                ProjectResponseMapper.ToResponse(operations.Register(request.Name)),
                                statusCode: StatusCodes.Status201Created)));
        }
    }
}
