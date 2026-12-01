using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>作業記録をSQLiteに保存するためのモデルを定義します。</summary>
internal sealed class TimeRecordDatabase : DbContext
{
    /// <summary>作業記録を格納するTimeRecordsテーブルに対応します。</summary>
    public DbSet<StoredTimeRecord> TimeRecords => Set<StoredTimeRecord>();

    /// <summary>保存先への接続前にSQLiteのモデルを構築できるようにします。</summary>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlite();

    /// <summary>読み取り専用のプロパティを作業記録の主キーと保存列に割り当てます。</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var record = modelBuilder.Entity<StoredTimeRecord>();
        record.HasKey(it => it.Id);
        record.Property(it => it.StartedAt);
        record.Property(it => it.EndedAt);
        record.Property<string?>("UserId");
    }
}
