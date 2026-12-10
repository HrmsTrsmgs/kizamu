using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Projects;

/// <summary>プロジェクトをSQLiteに保存するためのモデルを定義します。</summary>
internal sealed class ProjectDatabase : DbContext
{
    /// <summary>プロジェクトを格納するProjectsテーブルに対応します。</summary>
    public DbSet<StoredProject> Projects => Set<StoredProject>();

    /// <summary>SQLiteを使うようにコンテキストの接続設定を行います。</summary>
    /// <param name="optionsBuilder">接続先の種類を設定するオプションの構築元。</param>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlite();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var project = modelBuilder.Entity<StoredProject>();
        project.HasKey(project => project.Sequence);
        project.Property(project => project.Id).IsRequired();
    }
}
