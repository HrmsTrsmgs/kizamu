using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>SQLiteデータベースへの接続を保持する作業記録リポジトリです。</summary>
public sealed class DatabaseTimeRecordRepository : ITimeRecordRepository, IDisposable
{
    readonly DbContext database;

    /// <summary>保存先を指定します。</summary>
    /// <param name="connectionString">保存先の接続情報。</param>
    public DatabaseTimeRecordRepository(string connectionString)
    {
        var options = new DbContextOptionsBuilder().UseSqlite(connectionString).Options;
        database = new(options);
        database.Database.OpenConnection();
    }

    /// <summary>作業記録を追加します。</summary>
    /// <param name="timeRecord">追加する記録。</param>
    public void Add(TimeRecord timeRecord) => throw new NotImplementedException();

    /// <inheritdoc />
    public TimeRecord[] CopyAll() => [];

    /// <summary>保存先への接続を解放します。</summary>
    public void Dispose() => database.Dispose();

    /// <inheritdoc />
    public TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update) => throw new NotImplementedException();
}
