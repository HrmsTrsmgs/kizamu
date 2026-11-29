using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

public interface IProjectRepository
{
    void Add(Project project);
}
