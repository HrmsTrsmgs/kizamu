using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>作業記録データベースのマイグレーションを検証します。</summary>
public sealed class TimeRecordDatabaseMigrationTests
{
    /// <summary>空のSQLiteファイルへマイグレーションを適用し、未終了の作業記録を保存できることを確認します。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void 空のSQLiteファイルに初期マイグレーションを適用すると未終了の作業記録を保存できます()
    {
        using var ファイル = new TemporarySqliteDatabaseFile();
        File.Create(ファイル.FilePath).Dispose();
        using var データベース = new TimeRecordDatabase();
        データベース.Database.SetConnectionString(ファイル.ConnectionString);

        データベース.Database.Migrate();

        データベース.Database.GetAppliedMigrations().Should().NotBeEmpty();
        var 開始時刻 = new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
        データベース.TimeRecords.Add(new(Guid.NewGuid(), 開始時刻, null));
        データベース.SaveChanges().Should().Be(1);
    }
}
