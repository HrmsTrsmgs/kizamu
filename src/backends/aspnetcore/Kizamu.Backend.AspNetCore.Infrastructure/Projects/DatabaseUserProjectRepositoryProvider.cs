using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Projects;

/// <summary>SQLiteを使う利用者別のプロジェクトの保存先を提供します。</summary>
/// <param name="database">呼び出し側が接続を管理するSQLiteのプロジェクトリポジトリ。</param>
public sealed class DatabaseUserProjectRepositoryProvider(DatabaseProjectRepository database)
    : IUserProjectRepositoryProvider
{
    /// <inheritdoc />
    public IProjectRepository For(User user) => new UserProjectRepository(database, user);

    /// <summary>既存のSQLiteリポジトリを参照し、一人の利用者のプロジェクトだけを扱う保存先です。</summary>
    /// <param name="database">プロジェクトを格納するSQLiteリポジトリ。</param>
    /// <param name="user">保存先の所有者。</param>
    sealed class UserProjectRepository(DatabaseProjectRepository database, User user) : IProjectRepository
    {
        /// <inheritdoc />
        public IEnumerable<Project> All => database.ReadFor(user);

        /// <inheritdoc />
        public void Add(Project project) => database.AddFor(user, project);
    }
}
