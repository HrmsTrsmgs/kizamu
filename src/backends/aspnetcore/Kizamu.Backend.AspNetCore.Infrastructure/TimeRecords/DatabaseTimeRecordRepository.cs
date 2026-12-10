using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>SQLiteデータベースへの接続を保持する作業記録リポジトリです。</summary>
public sealed class DatabaseTimeRecordRepository : ITimeRecordRepository, IDisposable
{
    /// <summary>リポジトリと同じ期間、SQLite への接続と変更の追跡を保持します。</summary>
    readonly TimeRecordDatabase database = new();

    /// <summary>同じロックを共有するリポジトリ間で、更新対象の読み取りから保存までを直列化します。</summary>
    readonly Lock sync;

    /// <summary>保存先を開き、保留中のマイグレーションを適用してから利用可能にします。</summary>
    /// <param name="connectionString">保存先の接続情報。</param>
    /// <exception cref="Exception">保存先に接続できない、またはマイグレーションを適用できないとき。接続や適用の失敗をそのまま投げます。</exception>
    public DatabaseTimeRecordRepository(string connectionString)
        : this(connectionString, new())
    {
    }

    /// <summary>複数のリポジトリ間で更新を直列化して保存先を開き、保留中のマイグレーションを適用してから利用可能にします。</summary>
    /// <param name="connectionString">保存先の接続情報。</param>
    /// <param name="sync">更新を直列化する共有ロック。</param>
    /// <exception cref="Exception">保存先に接続できない、またはマイグレーションを適用できないとき。接続や適用の失敗をそのまま投げます。</exception>
    public DatabaseTimeRecordRepository(string connectionString, Lock sync)
    {
        this.sync = sync;
        database.Database.SetConnectionString(connectionString);
        database.Database.OpenConnection();
        // Migrate は未適用がなくてもロックを取るため、残ったロックで停止しないよう未適用がある場合だけ呼びます。
        if (database.Database.GetPendingMigrations().Any())
            database.Database.Migrate();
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
    public IEnumerable<TimeRecord> All =>
        from record in database.TimeRecords.AsNoTracking().AsEnumerable()
        select ToTimeRecord(record);

    /// <summary>指定した利用者の作業記録を読み取ります。</summary>
    /// <param name="user">記録を取得する利用者。</param>
    /// <returns>指定した利用者の作業記録。</returns>
    internal IEnumerable<TimeRecord> ReadFor(User user) =>
        from record in RecordsFor(user).AsNoTracking()
        select ToTimeRecord(record);

    /// <summary>利用者が所有する記録だけを対象にします。</summary>
    IQueryable<StoredTimeRecord> RecordsFor(User user) =>
        from record in database.TimeRecords
        where record.UserId == user.Id
        select record;

    /// <summary>保存先への接続を解放します。</summary>
    public void Dispose() => database.Dispose();

    /// <inheritdoc />
    public TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update) => Update(database.TimeRecords, id, update);

    /// <summary>指定された保存済み記録だけを、既存の更新手順で変更します。</summary>
    TimeRecord Update(
        IQueryable<StoredTimeRecord> records,
        Guid id,
        Func<TimeRecord, TimeRecord> update)
    {
        lock (sync)
        {
            var record =
                records.SingleOrDefault(record => record.Id == id)
                    ?? throw new TimeRecordNotFoundException();

            var updated = update(ToTimeRecord(record));
            database.Entry(record).CurrentValues.SetValues(updated);
            database.SaveChanges();
            return updated;
        }
    }

    /// <summary>利用者を指定した更新の呼び出しを、既存の更新処理に渡します。</summary>
    /// <param name="user">更新を要求した利用者。</param>
    /// <param name="id">更新する記録の識別子。</param>
    /// <param name="update">現在の記録から更新後の記録を得る処理。</param>
    /// <returns>更新後の記録。</returns>
    internal TimeRecord UpdateFor(User user, Guid id, Func<TimeRecord, TimeRecord> update) =>
        Update(RecordsFor(user), id, update);

    /// <summary>保存した識別子と開始・終了時刻から、更新や列挙に渡す作業記録を復元します。</summary>
    static TimeRecord ToTimeRecord(StoredTimeRecord record) => new(record.Id, record.StartedAt, record.EndedAt);
}
