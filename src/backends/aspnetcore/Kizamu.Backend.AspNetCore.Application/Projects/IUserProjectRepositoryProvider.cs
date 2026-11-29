using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

public interface IUserProjectRepositoryProvider
{
    IProjectRepository For(User user);
}
