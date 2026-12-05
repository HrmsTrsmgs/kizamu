using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>SQLiteデータベースへの接続を保持する作業記録リポジトリです。</summary>
public sealed class DatabaseTimeRecordRepository : ITimeRecordRepository, IDisposable
{
    /// <summary>リポジトリと同じ期間、SQLite への接続と変更の追跡を保持します。</summary>
    readonly TimeRecordDatabase database = new();

    /// <summary>同じインスタンスへの更新要求を直列化し、変更元を読み取ってから保存するまでを一つの操作にします。</summary>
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
    public void Add(TimeRecord timeRecord) => Add(timeRecord, null);

    /// <summary>利用者を指定して作業記録を追加します。</summary>
    /// <param name="user">記録を追加する利用者。</param>
    /// <param name="timeRecord">追加する記録。</param>
    internal void AddFor(User user, TimeRecord timeRecord) => Add(timeRecord, user.Id);

    /// <summary>利用者IDを含む作業記録を保存します。</summary>
    void Add(TimeRecord timeRecord, string? userId)
    {
        database.TimeRecords.Add(new(timeRecord.Id, timeRecord.StartedAt, timeRecord.EndedAt) { UserId = userId });
        database.SaveChanges();
    }

    /// <inheritdoc />
    /// <remarks>SQLiteでの保存順は未実装です。</remarks>
    public IEnumerable<TimeRecord> All =>
        from record in database.TimeRecords.AsNoTracking().AsEnumerable()
        select ToTimeRecord(record);

    /// <summary>指定した利用者の作業記録を読み取ります。</summary>
    /// <param name="user">記録を取得する利用者。</param>
    /// <returns>指定した利用者の作業記録。</returns>
    internal IEnumerable<TimeRecord> ReadFor(User user) =>
        from record in database.TimeRecords.AsNoTracking()
        where record.UserId == user.Id
        select ToTimeRecord(record);

    /// <summary>保存先への接続を解放します。</summary>
    public void Dispose() => database.Dispose();

    /// <inheritdoc />
    public TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update)
    {
        lock (sync)
        {
            var record =
                database.TimeRecords.SingleOrDefault(record => record.Id == id)
                    ?? throw new TimeRecordNotFoundException();

            var updated = update(ToTimeRecord(record));
            database.Entry(record).CurrentValues.SetValues(updated);
            database.SaveChanges();
            return updated;
        }
    }

    /// <summary>保存した識別子と開始・終了時刻から、更新や列挙に渡す作業記録を復元します。</summary>
    static TimeRecord ToTimeRecord(StoredTimeRecord record) => new(record.Id, record.StartedAt, record.EndedAt);
}
