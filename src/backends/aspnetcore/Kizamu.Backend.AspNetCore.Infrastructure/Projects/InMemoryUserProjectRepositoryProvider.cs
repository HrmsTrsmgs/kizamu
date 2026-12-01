using System.Collections.Concurrent;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Projects;

public sealed class InMemoryUserProjectRepositoryProvider : IUserProjectRepositoryProvider
{
    readonly ConcurrentDictionary<User, InMemoryProjectRepository> repositories = new();

    public IProjectRepository For(User user) => repositories.GetOrAdd(user, static _ => new());

    sealed class InMemoryProjectRepository : IProjectRepository
    {
        readonly List<Project> projects = [];

        public Project[] CopyAll() => [.. projects];

        public void Add(Project project) => projects.Add(project);
    }
}
