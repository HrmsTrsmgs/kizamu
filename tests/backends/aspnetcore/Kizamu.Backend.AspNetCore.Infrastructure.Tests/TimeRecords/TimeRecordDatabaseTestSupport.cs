using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>SQLiteデータベースとの接続先を設定したテスト用コンテキストを用意します。</summary>
static class TimeRecordDatabaseTestSupport
{
    /// <summary>接続先を設定したコンテキストを作ります。接続の開始やスキーマ作成は行いません。</summary>
    public static TimeRecordDatabase CreateConfiguredDatabase(string connectionString)
    {
        var database = new TimeRecordDatabase();
        database.Database.SetConnectionString(connectionString);
        return database;
    }
}
