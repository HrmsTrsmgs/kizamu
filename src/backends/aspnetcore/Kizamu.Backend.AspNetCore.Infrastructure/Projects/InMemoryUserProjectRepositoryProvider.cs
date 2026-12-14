using System.Collections.Concurrent;
using System.Collections.Immutable;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Projects;

/// <summary>同じ識別子の利用者には、同じメモリ上のプロジェクト保存先を提供します。</summary>
public sealed class InMemoryUserProjectRepositoryProvider : IUserProjectRepositoryProvider
{
    /// <summary>利用者をキーとして、このプロバイダーの存続中は各保存先を共有します。</summary>
    readonly ConcurrentDictionary<User, InMemoryProjectRepository> repositories = new();

    /// <inheritdoc />
    public IProjectRepository For(User user) => repositories.GetOrAdd(user, static _ => new());

    /// <summary>一人の利用者が登録したプロジェクトを追加順に保持します。</summary>
    sealed class InMemoryProjectRepository : IProjectRepository
    {
        /// <summary>登録順のプロジェクト一覧です。更新時も読取側に一貫した一覧を提供します。</summary>
        ImmutableList<Project> projects = [];

        /// <inheritdoc />
        public IEnumerable<Project> All => Volatile.Read(ref projects);

        /// <inheritdoc />
        public void Add(Project project) =>
            ImmutableInterlocked.Update(ref projects, static (current, addedProject) => current.Add(addedProject), project);

        /// <inheritdoc />
        public bool TryReplace(Project project) =>
            ImmutableInterlocked.Update(
                ref projects,
                static (current, replacement) =>
                {
                    var index = current.FindIndex(saved => saved.Id == replacement.Id);
                    return index < 0 ? current : current.SetItem(index, replacement);
                },
                project);
    }
}
