using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

public sealed class ProjectOperations(IProjectRepository repository)
{
    public RegisterProjectResult Register(string name)
    {
        var project = new Project(name);
        repository.Add(project);
        return new RegisterProjectResult(project.Name);
    }

    public GetProjectResult[] GetProjects() =>
        [.. from project in repository.CopyAll()
            select new GetProjectResult(project.Name)];
}
