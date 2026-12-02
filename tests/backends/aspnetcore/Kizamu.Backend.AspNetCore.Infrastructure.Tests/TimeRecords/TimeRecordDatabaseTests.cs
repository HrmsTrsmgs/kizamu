using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>SQLiteに保存した作業記録の項目を検証します。</summary>
public sealed class TimeRecordDatabaseTests
{
    /// <summary>モデルから作成したデータベースに利用者IDが保存されることを確認します。</summary>
    [Fact]
    public void 作業記録に保存した利用者IDをSQLiteから読み戻せます()
    {
        using var データベース = OpenDatabase("Data Source=:memory:");
        データベース.Database.OpenConnection();
        データベース.Database.EnsureCreated();
        var 記録ID = Guid.NewGuid();

        SaveRecord(データベース, 記録ID, "first-user");

        ReadUserId(データベース, 記録ID).Should().Be("first-user");
    }

    /// <summary>マイグレーションで作成したファイルを開き直して利用者IDを復元できることを確認します。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void マイグレーションで作成したSQLiteファイルを開き直すと作業記録の利用者IDを読み戻せます()
    {
        using var ファイル = new TemporarySqliteDatabaseFile();
        var 記録ID = Guid.NewGuid();
        using (var 書き込み側 = OpenDatabase(ファイル.ConnectionString))
        {
            書き込み側.Database.Migrate();
            SaveRecord(書き込み側, 記録ID, "first-user");
        }

        using var 読み取り側 = OpenDatabase(ファイル.ConnectionString);
        ReadUserId(読み取り側, 記録ID).Should().Be("first-user");
    }

    /// <summary>指定したSQLiteデータベースを利用するコンテキストを用意します。</summary>
    static TimeRecordDatabase OpenDatabase(string connectionString)
    {
        var database = new TimeRecordDatabase();
        database.Database.SetConnectionString(connectionString);
        return database;
    }

    /// <summary>指定した記録に利用者IDを設定して保存します。</summary>
    static void SaveRecord(TimeRecordDatabase database, Guid recordId, string userId)
    {
        var record = database.TimeRecords.Add(new(recordId, DateTimeOffset.UnixEpoch, null));
        record.Property<string>("UserId").CurrentValue = userId;
        database.SaveChanges();
    }

    /// <summary>記録IDで保存済みの行を特定し、利用者IDだけを問い合わせます。</summary>
    static string ReadUserId(TimeRecordDatabase database, Guid recordId) =>
        (from record in database.TimeRecords
         where record.Id == recordId
         select EF.Property<string>(record, "UserId")).Single();
}
