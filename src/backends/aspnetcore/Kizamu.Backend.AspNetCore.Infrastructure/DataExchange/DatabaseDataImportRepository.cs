using Kizamu.Backend.AspNetCore.Infrastructure.Database;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.DataExchange;

/// <summary>本人のプロジェクトと作業記録を一括保存します。</summary>
/// <param name="connectionString">保存先の接続情報。</param>
public sealed class DatabaseDataImportRepository(string connectionString) : IDisposable
{
    /// <summary>一括保存に使用する接続と変更追跡を保持します。</summary>
    readonly KizamuDatabase database = KizamuDatabase.Open(connectionString);

    /// <summary>指定した本人のプロジェクトと作業記録を一括で追記します。</summary>
    /// <param name="user">データの所有者。</param>
    /// <param name="projects">追記するプロジェクト。</param>
    /// <param name="records">追記する作業記録。</param>
    public void AppendFor(User user, IEnumerable<Project> projects, IEnumerable<TimeRecord> records)
    {
        database.Projects.AddRange(
            projects.Select(project => new StoredProject(project.Id!, project.Name, user.Id)));

        database.TimeRecords.AddRange(
            records.Select(record => new StoredTimeRecord(record.Id, record.StartedAt, record.EndedAt)
            {
                UserId = user.Id,
                ProjectId = record.Project?.Id,
                ProjectName = record.Project?.Name
            }));

        database.SaveChanges();
    }

    /// <summary>保存先への接続を解放します。</summary>
    public void Dispose() => database.Dispose();
}
