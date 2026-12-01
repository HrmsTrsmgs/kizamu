using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>SQLiteデータベースへの接続を保持する作業記録リポジトリです。</summary>
public sealed class DatabaseTimeRecordRepository : ITimeRecordRepository, IDisposable
{
    /// <summary>リポジトリと同じ期間、SQLite への接続と変更の追跡を保持します。</summary>
    readonly TimeRecordDatabase database;
    /// <summary>同じインスタンスへの更新要求を直列化し、変更元を読み取ってから保存するまでを一つの操作にします。</summary>
    readonly Lock sync = new();

    /// <summary>保存先を指定します。</summary>
    /// <param name="connectionString">保存先の接続情報。</param>
    public DatabaseTimeRecordRepository(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TimeRecordDatabase>().UseSqlite(connectionString).Options;
        database = new(options);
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

    /// <summary>保存した識別子と開始・終了時刻から、更新や列挙に渡す作業記録を復元します。</summary>
    static TimeRecord ToTimeRecord(StoredTimeRecord record) => new(record.Id, record.StartedAt, record.EndedAt);

    /// <summary>作業記録の行とドメインの作業記録を分けて SQLite に保存するためのコンテキストです。</summary>
    sealed class TimeRecordDatabase(DbContextOptions<TimeRecordDatabase> options) : DbContext(options)
    {
        /// <summary>作業記録の検索、追加、更新に使う行の集合です。</summary>
        public DbSet<StoredTimeRecord> TimeRecords => Set<StoredTimeRecord>();

        /// <summary>識別子を主キーにし、開始時刻と終了時刻を保存対象に含めます。</summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var record = modelBuilder.Entity<StoredTimeRecord>();
            record.HasKey(it => it.Id);
            record.Property(it => it.StartedAt);
            record.Property(it => it.EndedAt);
        }
    }

    /// <summary>SQLite に保存する一行です。未終了の記録は終了時刻を null として保持します。</summary>
    sealed class StoredTimeRecord(Guid id, DateTimeOffset startedAt, DateTimeOffset? endedAt)
    {
        /// <summary>データベースの行を読み取る際に EF Core がインスタンスを生成するための初期値を用意します。</summary>
        private StoredTimeRecord() : this(Guid.Empty, default, null) { }

        /// <summary>保存済みの作業記録を一意に識別する主キーです。</summary>
        public Guid Id { get; } = id;

        /// <summary>記録が開始された時刻です。終了時にも元の値を保持します。</summary>
        public DateTimeOffset StartedAt { get; } = startedAt;

        /// <summary>記録が終了した時刻です。記録中は null です。</summary>
        public DateTimeOffset? EndedAt { get; } = endedAt;
    }
}
