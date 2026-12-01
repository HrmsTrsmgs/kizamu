using System.Data.Common;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>データベース接続を閉じて開き直したときの記録の復元を検証します。</summary>
public sealed class DatabaseTimeRecordRepositoryTests
{
    /// <summary>ファイルを再度開くと、未終了の作業記録が元の識別子と開始時刻を持ち、終了時刻は null のままになることを確かめます。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void 未終了の記録を保存したSQLiteファイルを開き直すと同じ記録を復元できます()
    {
        var 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
        var 開始時刻 = new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
        var 一時ディレクトリ = Directory.CreateTempSubdirectory("kizamu-time-records-");
        try
        {
            var 接続文字列 = ファイル用の接続文字列を作成(一時ディレクトリ);
            using (var 書き込み側 = new DatabaseTimeRecordRepository(接続文字列))
            {
                書き込み側.Add(new TimeRecord(記録ID, 開始時刻, null));
            }

            using var 読み取り側 = new DatabaseTimeRecordRepository(接続文字列);
            var 復元された記録 = 読み取り側.All.Should().ContainSingle().Which;
            復元された記録.Id.Should().Be(記録ID);
            復元された記録.StartedAt.Should().Be(開始時刻);
            復元された記録.EndedAt.Should().BeNull();
        }
        finally
        {
            一時ディレクトリ.Delete(recursive: true);
        }
    }

    /// <summary>テスト専用ファイルに接続し、破棄後にファイルを削除できるようプールを無効にした接続文字列を返します。</summary>
    static string ファイル用の接続文字列を作成(DirectoryInfo 一時ディレクトリ) =>
        new DbConnectionStringBuilder
        {
            ["Data Source"] = Path.Combine(一時ディレクトリ.FullName, "time-records.db"),
            ["Pooling"] = false,
        }.ConnectionString;
}
