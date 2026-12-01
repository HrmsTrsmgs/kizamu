using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>SQLiteデータベースへの接続を保持する作業記録リポジトリです。</summary>
public sealed class DatabaseTimeRecordRepository : ITimeRecordRepository, IDisposable
{
    readonly TimeRecordDatabase database;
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

    static TimeRecord ToTimeRecord(StoredTimeRecord record) => new(record.Id, record.StartedAt, record.EndedAt);

    sealed class TimeRecordDatabase(DbContextOptions<TimeRecordDatabase> options) : DbContext(options)
    {
        public DbSet<StoredTimeRecord> TimeRecords => Set<StoredTimeRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var record = modelBuilder.Entity<StoredTimeRecord>();
            record.HasKey(it => it.Id);
            record.Property(it => it.StartedAt);
            record.Property(it => it.EndedAt);
        }
    }

    sealed class StoredTimeRecord(Guid id, DateTimeOffset startedAt, DateTimeOffset? endedAt)
    {
        private StoredTimeRecord() : this(Guid.Empty, default, null) { }

        public Guid Id { get; } = id;

        public DateTimeOffset StartedAt { get; } = startedAt;

        public DateTimeOffset? EndedAt { get; } = endedAt;
    }
}
