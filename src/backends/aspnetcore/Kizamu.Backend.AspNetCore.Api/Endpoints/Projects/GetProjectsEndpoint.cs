using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

static class GetProjectsEndpoint
{
    extension(RouteGroupBuilder self)
    {
        internal void MapGetProjectsEndpoint()
        {
            self.MapGet(
                "/",
                (HttpRequest httpRequest, AuthenticatedProjectOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        httpRequest, authentication.ForTokenAsync,
                        operations => Results.Json(operations.GetProjects().Select(it => new ProjectResponse(it.Id, it.Name))
                            .ToArray())));
        }
    }
}
