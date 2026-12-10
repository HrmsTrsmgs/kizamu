using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Projects;

/// <summary>SQLiteデータベースへの接続を保持するプロジェクトリポジトリです。</summary>
public sealed class DatabaseProjectRepository : IDisposable
{
    /// <summary>リポジトリと同じ期間、SQLite への接続と変更の追跡を保持します。</summary>
    readonly ProjectDatabase database = new();

    /// <summary>保存先を開き、保留中のマイグレーションを適用してから利用可能にします。</summary>
    /// <param name="connectionString">保存先の接続情報。</param>
    /// <exception cref="Exception">保存先に接続できない、またはマイグレーションを適用できないとき。接続や適用の失敗をそのまま投げます。</exception>
    public DatabaseProjectRepository(string connectionString)
    {
        database.Database.SetConnectionString(connectionString);
        database.Database.OpenConnection();
        // Migrate は未適用がなくてもロックを取るため、残ったロックで停止しないよう未適用がある場合だけ呼びます。
        if (database.Database.GetPendingMigrations().Any())
            database.Database.Migrate();
    }

    /// <summary>利用者を指定してプロジェクトを保存します。</summary>
    /// <param name="user">プロジェクトを登録する利用者。</param>
    /// <param name="project">保存するプロジェクト。識別子を持つプロジェクトであることが前提です。</param>
    /// <exception cref="InvalidOperationException">識別子を持たないプロジェクトを渡したとき。この場合は何も保存しません。</exception>
    internal void AddFor(User user, Project project)
    {
        var id = project.Id ?? throw new InvalidOperationException("保存するプロジェクトには識別子が必要です。");
        database.Projects.Add(new(id, project.Name, user.Id));
        database.SaveChanges();
    }

    /// <summary>指定した利用者が登録したプロジェクトを登録順に読み取ります。</summary>
    /// <param name="user">プロジェクトを取得する利用者。</param>
    /// <returns>指定した利用者のプロジェクト。登録がなければ空です。</returns>
    internal IEnumerable<Project> ReadFor(User user) =>
        from project in database.Projects
        where project.UserId == user.Id
        orderby project.Sequence
        select new Project(project.Name, project.Id);

    /// <summary>保存先への接続を解放します。</summary>
    public void Dispose() => database.Dispose();
}
