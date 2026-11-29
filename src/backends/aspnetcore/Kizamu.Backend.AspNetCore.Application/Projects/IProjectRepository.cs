using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

public interface IProjectRepository
{
    Project[] CopyAll();

    void Add(Project project);
}
