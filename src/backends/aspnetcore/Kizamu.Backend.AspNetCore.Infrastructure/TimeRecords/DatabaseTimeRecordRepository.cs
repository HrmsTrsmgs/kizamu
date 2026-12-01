using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>SQLiteデータベースへの接続を保持する作業記録リポジトリです。</summary>
public sealed class DatabaseTimeRecordRepository : ITimeRecordRepository, IDisposable
{
    /// <summary>このリポジトリが破棄されるまで保存先との接続を保持します。</summary>
    readonly TimeRecordDatabase database = new();

    /// <summary>同じリポジトリで記録を更新する処理を直列に実行します。</summary>
    readonly Lock sync = new();

    /// <summary>保存先を指定します。</summary>
    /// <param name="connectionString">保存先の接続情報。</param>
    public DatabaseTimeRecordRepository(string connectionString)
    {
        database.Database.SetConnectionString(connectionString);
        database.Database.OpenConnection();
        database.Database.EnsureCreated();
    }

    /// <summary>作業記録を追加します。</summary>
    /// <param name="timeRecord">追加する記録。</param>
    public void Add(TimeRecord timeRecord)
    {
        database.TimeRecords.Add(new(timeRecord.Id, timeRecord.StartedAt, timeRecord.EndedAt));
        database.SaveChanges();
    }

    /// <inheritdoc />
    /// <remarks>SQLiteでの保存順は未実装です。</remarks>
    public IEnumerable<TimeRecord> All =>
        from record in database.TimeRecords.AsNoTracking().AsEnumerable()
        select ToTimeRecord(record);

    /// <summary>保存先への接続を解放します。</summary>
    public void Dispose() => database.Dispose();

    /// <inheritdoc />
    public TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update)
    {
        lock (sync)
        {
            var record = database.TimeRecords.SingleOrDefault(record => record.Id == id)
                ?? throw new TimeRecordNotFoundException();

            var updated = update(ToTimeRecord(record));
            database.Entry(record).CurrentValues.SetValues(updated);
            database.SaveChanges();
            return updated;
        }
    }

    /// <summary>保存済みの値からドメインの作業記録を復元します。</summary>
    static TimeRecord ToTimeRecord(StoredTimeRecord record) => new(record.Id, record.StartedAt, record.EndedAt);
}
