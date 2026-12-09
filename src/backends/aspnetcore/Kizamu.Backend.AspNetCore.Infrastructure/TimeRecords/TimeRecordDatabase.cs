using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>作業記録をSQLiteに保存するためのモデルを定義します。</summary>
internal sealed class TimeRecordDatabase : DbContext
{
    /// <summary>作業記録を格納するTimeRecordsテーブルに対応します。</summary>
    public DbSet<StoredTimeRecord> TimeRecords => Set<StoredTimeRecord>();

    /// <summary>SQLite保存先を利用するデータベースの設定を行います。</summary>
    /// <param name="optionsBuilder">このデータベースのSQLiteプロバイダーを構成するビルダー。</param>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlite();

    /// <summary>作業記録の識別子を主キーとし、開始・終了時刻と任意の利用者識別子を保存できるモデルを定義します。</summary>
    /// <param name="modelBuilder">作業記録の保存形式を構成するビルダー。</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var record = modelBuilder.Entity<StoredTimeRecord>();
        record.HasKey(it => it.Id);
        record.Property(it => it.StartedAt);
        record.Property(it => it.EndedAt);
        record.Property<string?>("UserId");
    }
}
