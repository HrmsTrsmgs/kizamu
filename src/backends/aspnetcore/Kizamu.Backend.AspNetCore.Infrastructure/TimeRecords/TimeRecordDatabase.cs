using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>作業記録をSQLiteに保存するためのモデルを定義します。</summary>
internal sealed class TimeRecordDatabase : DbContext
{
    /// <summary>作業記録を格納するTimeRecordsテーブルに対応します。</summary>
    public DbSet<StoredTimeRecord> TimeRecords => Set<StoredTimeRecord>();

    /// <summary>保存先への接続前にSQLiteのモデルを構築できるようにします。</summary>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlite();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoredTimeRecord>()
            .HasKey(record => record.Sequence);

        modelBuilder.Entity<StoredTimeRecord>()
            .HasIndex(record => record.Id)
            .IsUnique();
    }
}
