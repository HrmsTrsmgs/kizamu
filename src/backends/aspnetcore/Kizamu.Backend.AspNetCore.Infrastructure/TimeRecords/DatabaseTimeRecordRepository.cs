using System.Globalization;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>SQLiteデータベースへの接続を保持する作業記録リポジトリです。</summary>
public sealed class DatabaseTimeRecordRepository : ITimeRecordRepository, IDisposable
{
    readonly TimeRecordDatabase database;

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
    public TimeRecord[] CopyAll() =>
        [.. database.TimeRecords
            .OrderBy(it => it.Sequence)
            .Select(it => new TimeRecord(it.Id, it.StartedAt, it.EndedAt))];

    /// <summary>保存先への接続を解放します。</summary>
    public void Dispose() => database.Dispose();

    /// <inheritdoc />
    public TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update) => throw new NotImplementedException();

    sealed class TimeRecordDatabase(DbContextOptions<TimeRecordDatabase> options) : DbContext(options)
    {
        public DbSet<StoredTimeRecord> TimeRecords => Set<StoredTimeRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var record = modelBuilder.Entity<StoredTimeRecord>();
            record.HasKey(it => it.Sequence);
            record.Property(it => it.Sequence).ValueGeneratedOnAdd();
            record.Property(it => it.StartedAt).HasConversion(CreateDateTimeOffsetConverter());
            record.Property(it => it.EndedAt).HasConversion(CreateNullableDateTimeOffsetConverter());
        }

        static ValueConverter<DateTimeOffset, string> CreateDateTimeOffsetConverter() =>
            new(it => it.ToString("O", CultureInfo.InvariantCulture), it => DateTimeOffset.Parse(it, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

        static ValueConverter<DateTimeOffset?, string?> CreateNullableDateTimeOffsetConverter() =>
            new(it => it.HasValue ? it.Value.ToString("O", CultureInfo.InvariantCulture) : null,
                it => it == null ? null : DateTimeOffset.Parse(it, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
    }

    sealed class StoredTimeRecord(Guid id, DateTimeOffset startedAt, DateTimeOffset? endedAt)
    {
        private StoredTimeRecord() : this(Guid.Empty, default, null) { }

        public long Sequence { get; private set; }

        public Guid Id { get; } = id;

        public DateTimeOffset StartedAt { get; } = startedAt;

        public DateTimeOffset? EndedAt { get; } = endedAt;
    }
}
