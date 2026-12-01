using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

public sealed class ProjectOperations(IProjectRepository repository)
{
    public RegisterProjectResult Register(string name)
    {
        var id = Guid.NewGuid().ToString();
        var project = new Project(name, id);
        repository.Add(project);
        return new RegisterProjectResult(id, project.Name);
    }

    public GetProjectResult[] GetProjects() =>
        [.. from project in repository.CopyAll()
            select new GetProjectResult(project.Id, project.Name)];
}
