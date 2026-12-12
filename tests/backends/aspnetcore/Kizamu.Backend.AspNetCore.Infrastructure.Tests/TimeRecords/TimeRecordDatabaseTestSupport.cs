using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>SQLiteデータベースとの接続先を設定したテスト用コンテキストを用意します。</summary>
static class TimeRecordDatabaseTestSupport
{
    /// <summary>接続先を設定したコンテキストを作ります。接続の開始やスキーマ作成は行いません。</summary>
    /// <param name="connectionString">コンテキストに設定するテスト用 SQLite データベースの接続文字列。</param>
    /// <returns>接続先のみを設定したコンテキスト。接続・スキーマ作成・破棄は呼び出し側で行います。</returns>
    public static TimeRecordDatabase CreateConfiguredDatabase(string connectionString)
    {
        var database = new TimeRecordDatabase();
        database.Database.SetConnectionString(connectionString);
        return database;
    }
}
