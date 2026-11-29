using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

public sealed class ProjectOperationsFactory(IUserProjectRepositoryProvider repositoryProvider)
{
    public ProjectOperations For(User user) => new(repositoryProvider.For(user));
}
