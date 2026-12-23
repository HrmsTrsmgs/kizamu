using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Database;

/// <summary>作業記録とプロジェクトを一つのSQLiteデータベースに保存するためのモデルを定義します。</summary>
internal sealed class KizamuDatabase : DbContext
{
    /// <summary>作業記録を格納するTimeRecordsテーブルに対応します。</summary>
    public DbSet<StoredTimeRecord> TimeRecords => Set<StoredTimeRecord>();

    /// <summary>プロジェクトを格納するProjectsテーブルに対応します。</summary>
    public DbSet<StoredProject> Projects => Set<StoredProject>();

    /// <summary>保存先を開き、保留中のマイグレーションを適用してから利用できるコンテキストを返します。</summary>
    /// <param name="connectionString">保存先の接続情報。</param>
    /// <returns>接続を開いたコンテキスト。呼び出し側が破棄します。</returns>
    /// <exception cref="Exception">保存先に接続できない、またはマイグレーションを適用できないとき。接続や適用の失敗をそのまま投げます。</exception>
    public static KizamuDatabase Open(string connectionString)
    {
        var database = new KizamuDatabase();
        database.Database.SetConnectionString(connectionString);
        database.Database.OpenConnection();
        // Migrate は未適用がなくてもロックを取るため、残ったロックで停止しないよう未適用がある場合だけ呼びます。
        if (database.Database.GetPendingMigrations().Any())
            database.Database.Migrate();
        return database;
    }

    /// <summary>保存先への接続前にSQLiteのモデルを構築できるようにします。</summary>
    /// <param name="optionsBuilder">接続先の種類を設定するオプションの構築元。</param>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlite();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoredTimeRecord>()
            .HasKey(record => record.Sequence);

        modelBuilder.Entity<StoredTimeRecord>()
            .HasIndex(record => record.Id)
            .IsUnique();

        modelBuilder.Entity<StoredProject>()
            .HasKey(project => project.Sequence);

        // Name・UserId と異なり、Id はこの指定を外すとマイグレーションで NULL 許容の列になるため、必須を明示します。
        modelBuilder.Entity<StoredProject>()
            .Property(project => project.Id)
            .IsRequired();
    }
}
