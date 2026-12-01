using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Projects;

public sealed class AuthenticatedProjectOperationsProvider(
    GoogleIdTokenVerifier verifier,
    ProjectOperationsFactory projects)
{
    public async Task<ProjectOperations?> ForTokenAsync(string idToken)
    {
        var user = await verifier.VerifyAsync(idToken);
        return user is null ? null : projects.For(user);
    }
}
