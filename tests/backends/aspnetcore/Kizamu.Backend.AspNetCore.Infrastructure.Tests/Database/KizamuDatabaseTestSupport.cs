using Kizamu.Backend.AspNetCore.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Database;

/// <summary>SQLiteデータベースとの接続先を設定したテスト用コンテキストを用意します。</summary>
static class KizamuDatabaseTestSupport
{
    /// <summary>接続先を設定したコンテキストを作ります。接続の開始やスキーマ作成は行いません。</summary>
    public static KizamuDatabase CreateConfiguredDatabase(string connectionString)
    {
        var database = new KizamuDatabase();
        database.Database.SetConnectionString(connectionString);
        return database;
    }
}
