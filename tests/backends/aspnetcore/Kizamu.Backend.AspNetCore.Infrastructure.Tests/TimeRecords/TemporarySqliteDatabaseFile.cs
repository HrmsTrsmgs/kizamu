using System.Data.Common;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>テストごとのSQLiteデータベースファイルを一時ディレクトリに用意します。</summary>
sealed class TemporarySqliteDatabaseFile : IDisposable
{
    /// <summary>テスト専用ファイルを保持する一時ディレクトリです。</summary>
    readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("kizamu-time-records-");

    /// <summary>一時SQLiteデータベースファイルの絶対パスを取得します。</summary>
    public string FilePath => Path.Combine(directory.FullName, "time-records.db");

    /// <summary>接続プールを無効にしたSQLite接続文字列を取得します。</summary>
    public string ConnectionString =>
        new DbConnectionStringBuilder
        {
            ["Data Source"] = FilePath,
            ["Pooling"] = false,
        }.ConnectionString;

    /// <summary>一時データベースファイルとディレクトリを削除します。</summary>
    public void Dispose() => directory.Delete(recursive: true);
}
