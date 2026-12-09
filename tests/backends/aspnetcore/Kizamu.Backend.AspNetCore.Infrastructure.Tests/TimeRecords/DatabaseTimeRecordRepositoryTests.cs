using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>SQLiteを使う作業記録リポジトリの永続化を検証します。</summary>
public sealed class DatabaseTimeRecordRepositoryTests
{
    /// <summary>保存し、ファイルを開き直した後にも照合する記録の識別子です。</summary>
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    /// <summary>保存し、読み戻す記録の開始時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    /// <summary>SQLiteファイルへ保存する通常の未終了の記録です。</summary>
    readonly TimeRecord 記録 = new(記録ID, 開始時刻, null);

    /// <summary>ファイルを再度開くと、未終了の作業記録が元の識別子と開始時刻を持ち、終了時刻は null のままになることを確かめます。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void 未終了の記録を保存したSQLiteファイルを開き直すと同じ記録を復元できます()
    {
        using var ファイル = new TemporarySqliteDatabaseFile();
        using (var 書き込み側 = new DatabaseTimeRecordRepository(ファイル.ConnectionString))
        {
            書き込み側.Add(記録);
        }

        using var 読み取り側 = new DatabaseTimeRecordRepository(ファイル.ConnectionString);
        var 復元された記録 = 読み取り側.All.Should().ContainSingle().Which;
        復元された記録.Id.Should().Be(記録ID);
        復元された記録.StartedAt.Should().Be(開始時刻);
        復元された記録.EndedAt.Should().BeNull();
    }

    /// <summary>SQLite の接続ごとのインメモリデータベースに、作業記録保存先の共通契約を適用します。</summary>
    public sealed class InMemoryContractTests()
        : TimeRecordRepositoryContractTests(() => new DatabaseTimeRecordRepository("Data Source=:memory:"));

    /// <summary>統合用のデータベース接続で実施する作業記録の共通契約テストです。</summary>
    [Trait("Category", "Integration")]
    public sealed class IntegrationContractTests() : TimeRecordRepositoryContractTests(CreateRepository)
    {
        /// <summary>統合用の保存領域を分離・破棄できる構成が整うまで、この接続を使う契約ケースを保留します。</summary>
        /// <returns>統合用の保存先。現時点では Skip によって作成前にテストを保留します。</returns>
        static ITimeRecordRepository CreateRepository()
        {
            Assert.Skip("DB保存契約 1: 保存先の接続方法とテスト領域の隔離・破棄を整え、DB実装のRedに着手するときに解除する");
            return new DatabaseTimeRecordRepository("test-storage");
        }
    }
}
