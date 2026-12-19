using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Database;
using Kizamu.Backend.AspNetCore.Infrastructure.Tests.Database;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Backend.AspNetCore.TestSupport;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>SQLiteを使う作業記録リポジトリの永続化を検証します。</summary>
public sealed class DatabaseTimeRecordRepositoryTests
{
    /// <summary>利用者を指定して追加した作業記録を、その利用者の記録として取得できることを確かめます。</summary>
    [Fact]
    public void 利用者を指定して追加した記録をその利用者の記録として取得できます()
    {
        var (tested, 利用者, 記録) = ArrangeFor利用者を指定して追加した記録をその利用者の記録として取得できます();

        using (tested)
        {
            tested.AddFor(利用者, 記録);

            tested.ReadFor(利用者).Should().Equal(記録);
        }
    }

    /// <summary>空のインメモリデータベースと、追加に使う利用者と作業記録を用意します。</summary>
    static (DatabaseTimeRecordRepository リポジトリ, User 利用者, TimeRecord 記録)
        ArrangeFor利用者を指定して追加した記録をその利用者の記録として取得できます() =>
        (new("Data Source=:memory:"), new("first-user"), TimeRecord.Start(DateTimeOffset.UnixEpoch));

    /// <summary>同じ SQLite データベースに二人分の記録がある場合も、指定した利用者の記録だけを取得できることを確かめます。</summary>
    [Fact]
    public void 同じSQLiteに二人分の記録がある場合も指定した利用者の記録だけを取得できます()
    {
        var (tested, 本人, 本人の記録) =
            ArrangeFor同じSQLiteに二人分の記録がある場合も指定した利用者の記録だけを取得できます();

        using (tested)
            tested.ReadFor(本人).Should().Equal(本人の記録);
    }

    /// <summary>同じインメモリデータベースに二人分の記録を保存し、一覧取得に使うリポジトリを用意します。</summary>
    static (DatabaseTimeRecordRepository リポジトリ, User 本人, TimeRecord 本人の記録)
        ArrangeFor同じSQLiteに二人分の記録がある場合も指定した利用者の記録だけを取得できます()
    {
        var 接続文字列 = $"Data Source={Guid.NewGuid()};Mode=Memory;Cache=Shared;Pooling=False";
        using var データベース = KizamuDatabase.Open(接続文字列);

        var 本人 = new User("first-user");
        var 本人の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);
        (User 利用者, TimeRecord 記録)[] 作業記録 =
            [(本人, 本人の記録), (new User("second-user"), TimeRecord.Start(DateTimeOffset.UnixEpoch.AddHours(1)))];
        foreach (var (利用者, 記録) in 作業記録)
            データベース.TimeRecords.Add(new(記録.Id, 記録.StartedAt, 記録.EndedAt) { UserId = 利用者.Id });

        データベース.SaveChanges();
        return (new(接続文字列), 本人, 本人の記録);
    }

    /// <summary>所有者が終了した記録を、元の識別子と更新後の終了時刻で取得できることを確かめます。</summary>
    [Fact]
    public void 所有者が記録を終了すると同じ記録を終了時刻付きで取得できます()
    {
        var (tested, 所有者, 所有者の記録) = Arrange所有者の未終了の記録();
        var 終了時刻 = 所有者の記録.StartedAt.AddHours(1);

        using (tested)
        {
            tested.UpdateFor(所有者, 所有者の記録.Id, it => it.End(終了時刻));

            var 終了した記録 = tested.ReadFor(所有者).Should().ContainSingle().Which;
            終了した記録.Id.Should().Be(所有者の記録.Id);
            終了した記録.EndedAt.Should().Be(終了時刻);
        }
    }

    /// <summary>別の利用者が記録の終了を要求すると不在になり、所有者の記録が維持されることを確かめます。</summary>
    [Fact]
    public void 別の利用者が記録の終了を要求すると記録が見つからず所有者の記録は変わりません()
    {
        var (tested, 所有者, 所有者の記録, 別の利用者) =
            ArrangeFor別の利用者が記録の終了を要求すると記録が見つからず所有者の記録は変わりません();

        using (tested)
        {
            var 終了する =
                () => tested.UpdateFor(別の利用者, 所有者の記録.Id, it => it.End(it.StartedAt.AddHours(1)));

            終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
            tested.ReadFor(所有者).Should().Equal(所有者の記録);
        }
    }

    /// <summary>所有者の未終了の記録をSQLiteに保存し、更新を要求する別の利用者を用意します。</summary>
    static (DatabaseTimeRecordRepository リポジトリ, User 所有者, TimeRecord 所有者の記録, User 別の利用者)
        ArrangeFor別の利用者が記録の終了を要求すると記録が見つからず所有者の記録は変わりません()
    {
        var (tested, 所有者, 所有者の記録) = Arrange所有者の未終了の記録();
        return (tested, 所有者, 所有者の記録, new User("second-user"));
    }

    /// <summary>ファイルを開き直しても、終了した記録の識別子と開始時刻、指定した終了時刻を読み戻せることを確かめます。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void 記録を終了してSQLiteファイルを開き直すと終了時刻付きで同じ記録を復元できます()
    {
        using var ファイル = new TemporarySqliteDatabaseFile();
        var 記録 = ArrangeFor記録を終了してSQLiteファイルを開き直すと終了時刻付きで同じ記録を復元できます();
        var 終了時刻 = 記録.StartedAt.AddHours(1);

        using (var 書き込み側 = new DatabaseTimeRecordRepository(ファイル.ConnectionString))
        {
            書き込み側.Add(記録);
            書き込み側.Update(記録.Id, it => it.End(終了時刻));
        }

        using var 読み取り側 = new DatabaseTimeRecordRepository(ファイル.ConnectionString);
        var 復元された記録 = 読み取り側.All.Should().ContainSingle().Which;
        復元された記録.Id.Should().Be(記録.Id);
        復元された記録.StartedAt.Should().Be(記録.StartedAt);
        復元された記録.EndedAt.Should().Be(終了時刻);
    }

    /// <summary>SQLiteファイルに保存する未終了の記録を用意します。</summary>
    static TimeRecord ArrangeFor記録を終了してSQLiteファイルを開き直すと終了時刻付きで同じ記録を復元できます() =>
        new(
            Guid.Parse("019cde5b-4c00-7000-8000-000000000001"),
            new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero),
            null);

    /// <summary>読み取り専用の接続を開いた後、記録の追加で発生した書き込みエラーが呼び出し元に伝わることを確かめます。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void 読み取り専用のSQLiteに未終了の記録を追加すると書き込みの失敗が呼び出し元に伝わります()
    {
        using var ファイル = new TemporarySqliteDatabaseFile();
        var 未終了の記録 =
            ArrangeFor読み取り専用のSQLiteに未終了の記録を追加すると書き込みの失敗が呼び出し元に伝わります(ファイル);
        using var tested = new DatabaseTimeRecordRepository($"{ファイル.ConnectionString};Mode=ReadOnly");

        var 追加する = () => tested.Add(未終了の記録);

        追加する.Should().Throw<DbUpdateException>();
    }

    /// <summary>書き込み可能な接続でスキーマを作成して接続を閉じ、追加する未終了の記録を用意します。</summary>
    static TimeRecord ArrangeFor読み取り専用のSQLiteに未終了の記録を追加すると書き込みの失敗が呼び出し元に伝わります(
        TemporarySqliteDatabaseFile ファイル)
    {
        KizamuDatabase.Open(ファイル.ConnectionString).Dispose();
        return TimeRecord.Start(DateTimeOffset.UnixEpoch);
    }

    /// <summary>順序未指定の取得を反転する設定でも、追加した記録をすべて取得できることを確かめます。</summary>
    [Fact]
    public void SQLiteで順序未指定の取得を反転する設定でも一覧には追加した二件だけが含まれます()
    {
        using var tested = OrderedSqliteTestSupport.CreateDatabaseWithReversedUnorderedSelects();
        var 最初の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch.AddHours(1));
        var 次の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);

        tested.Add(最初の記録);
        tested.Add(次の記録);

        tested.All.Should().BeEquivalentTo([最初の記録, 次の記録]);
    }

    /// <summary>SQLite の接続ごとのインメモリデータベースに、作業記録保存先の共通契約を適用します。</summary>
    public sealed class InMemoryContractTests()
        : TimeRecordRepositoryContractTests(() => new DatabaseTimeRecordRepository("Data Source=:memory:"));

    /// <summary>所有者の未終了の記録をインメモリのSQLiteに保存します。</summary>
    static (DatabaseTimeRecordRepository リポジトリ, User 所有者, TimeRecord 所有者の記録)
        Arrange所有者の未終了の記録()
    {
        var tested = new DatabaseTimeRecordRepository("Data Source=:memory:");
        var 所有者 = new User("first-user");
        var 所有者の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);
        tested.AddFor(所有者, 所有者の記録);
        return (tested, 所有者, 所有者の記録);
    }
}
