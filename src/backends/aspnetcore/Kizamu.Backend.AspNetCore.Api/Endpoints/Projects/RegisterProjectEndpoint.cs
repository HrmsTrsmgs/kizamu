using Kizamu.Backend.AspNetCore.Infrastructure.Projects;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

static class RegisterProjectEndpoint
{
    extension(RouteGroupBuilder self)
    {
        internal void MapRegisterProjectEndpoint()
        {
            self.MapPost(
                "/",
                async (RegisterProjectRequest request, HttpRequest httpRequest, AuthenticatedProjectOperationsProvider authentication) =>
                {
                    const string bearerPrefix = "Bearer ";
                    var authorization = httpRequest.Headers.Authorization.ToString();
                    var operations = authorization.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase)
                        ? await authentication.ForTokenAsync(authorization[bearerPrefix.Length..])
                        : null;
                    return operations is null
                        ? Results.Unauthorized()
                        : Results.Json(new ProjectResponse(operations.Register(request.Name).Name), statusCode: StatusCodes.Status201Created);
                });
        }
    }
}
