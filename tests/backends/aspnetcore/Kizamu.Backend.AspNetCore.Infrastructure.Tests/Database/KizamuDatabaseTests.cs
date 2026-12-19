using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Database;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Database;

using static Kizamu.TestSupport.TestCancellation;
using static KizamuDatabaseTestSupport;

/// <summary>SQLiteに保存した作業記録の項目と、マイグレーション適用済みの保存先を開けることを検証します。</summary>
public sealed class KizamuDatabaseTests : IDisposable
{
    /// <summary>テストケースごとのSQLiteファイルです。ケースの終了時に削除します。</summary>
    readonly TemporarySqliteDatabaseFile ファイル = new();

    /// <summary>保存した行を読み戻す際の識別子です。</summary>
    readonly Guid 記録ID = Guid.NewGuid();

    /// <summary>マイグレーションを適用した保存先へ追加する通常の未終了の記録です。</summary>
    readonly StoredTimeRecord 未終了の記録;

    /// <summary>保存する記録を用意します。</summary>
    public KizamuDatabaseTests() =>
        未終了の記録 = new(記録ID, new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero), null);

    /// <summary>このケースのSQLiteファイルを削除します。</summary>
    public void Dispose() => ファイル.Dispose();

    /// <summary>モデルから作成したデータベースに利用者IDが保存されることを確認します。</summary>
    [Fact]
    public void 作業記録に保存した利用者IDをSQLiteから読み戻せます()
    {
        using var tested = CreateConfiguredDatabase("Data Source=:memory:");
        ArrangeFor作業記録に保存した利用者IDをSQLiteから読み戻せます(tested);

        SaveRecord(tested, 記録ID, "first-user");

        ReadUserId(tested, 記録ID).Should().Be("first-user");
    }

    /// <summary>記録を読み書きでき、コンテキストを破棄するまで保持されるインメモリ保存先を用意します。</summary>
    /// <param name="database">記録を読み書きできる状態にするテスト用コンテキスト。</param>
    static void ArrangeFor作業記録に保存した利用者IDをSQLiteから読み戻せます(KizamuDatabase database)
    {
        database.Database.OpenConnection();
        database.Database.EnsureCreated();
    }

    /// <summary>マイグレーションで作成したファイルを開き直して利用者IDを復元できることを確認します。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void マイグレーションで作成したSQLiteファイルを開き直すと作業記録の利用者IDを読み戻せます()
    {
        using (var 書き込み側 = CreateConfiguredDatabase(ファイル.ConnectionString))
        {
            書き込み側.Database.Migrate();
            SaveRecord(書き込み側, 記録ID, "first-user");
        }

        using var 読み取り側 = CreateConfiguredDatabase(ファイル.ConnectionString);
        ReadUserId(読み取り側, 記録ID).Should().Be("first-user");
    }

    /// <summary>空のSQLiteファイルへ現行のマイグレーションを適用し、未終了の作業記録を保存できることを確認します。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void 空のSQLiteファイルに現行のマイグレーションを適用すると未終了の作業記録を保存できます()
    {
        using var tested = ArrangeFor空のSQLiteファイルに現行のマイグレーションを適用すると未終了の作業記録を保存できます();

        tested.Database.Migrate();

        tested.Database.GetAppliedMigrations().Should().NotBeEmpty();
        tested.TimeRecords.Add(未終了の記録);
        tested.SaveChanges().Should().Be(1);
    }

    /// <summary>空のファイルを作り、そのファイルを接続先に指定します（マイグレーションはまだ適用しません）。</summary>
    /// <returns>マイグレーション適用前のファイルを接続先に設定したコンテキスト。</returns>
    KizamuDatabase ArrangeFor空のSQLiteファイルに現行のマイグレーションを適用すると未終了の作業記録を保存できます()
    {
        File.Create(ファイル.FilePath).Dispose();
        return CreateConfiguredDatabase(ファイル.ConnectionString);
    }

    /// <summary>適用済みのファイルにロック行が残っていても、保存先が待ち続けずに開けることを確かめます。</summary>
    /// <returns>保存先を開いて閉じ終えるか、時間切れの失敗を報告すると完了します。</returns>
    [Trait("Category", "Integration")]
    [Fact]
    public async Task マイグレーション適用済みのSQLiteファイルにロック行が残っていても保存先を開けます()
    {
        ArrangeForマイグレーション適用済みのSQLiteファイルにロック行が残っていても保存先を開けます();

        var 保存先を開く =
            () => Task.Run(() => KizamuDatabase.Open(ファイル.ConnectionString).Dispose(), CancellationToken);

        await 保存先を開く.Should().CompleteWithinAsync(TimeSpan.FromSeconds(30));
    }

    /// <summary>保存先のマイグレーションを適用してから、適用の中断で残るロック行を追加します。</summary>
    void ArrangeForマイグレーション適用済みのSQLiteファイルにロック行が残っていても保存先を開けます()
    {
        KizamuDatabase.Open(ファイル.ConnectionString).Dispose();
        using var database = CreateConfiguredDatabase(ファイル.ConnectionString);
        database.Database.ExecuteSqlRaw(
            """INSERT INTO "__EFMigrationsLock" ("Id", "Timestamp") VALUES (1, '2026-08-01 00:00:00+00:00')""");
    }

    /// <summary>指定した記録IDと利用者IDを持つ進行中の記録を保存します。</summary>
    /// <param name="database">作業記録を追加し、変更を確定するコンテキスト。</param>
    /// <param name="recordId">保存する進行中の記録の識別子。</param>
    /// <param name="userId">記録の所有者として保存する利用者識別子。</param>
    static void SaveRecord(KizamuDatabase database, Guid recordId, string userId)
    {
        database.TimeRecords.Add(new(recordId, DateTimeOffset.UnixEpoch, null) { UserId = userId });
        database.SaveChanges();
    }

    /// <summary>指定の作業記録に保存されている利用者識別子を取得します。</summary>
    /// <param name="database">保存済みの作業記録を問い合わせるコンテキスト。</param>
    /// <param name="recordId">利用者識別子の読み取り対象となる記録の識別子。</param>
    /// <returns>指定の記録に対応する行の利用者識別子。</returns>
    /// <exception cref="InvalidOperationException">指定した識別子に対応する保存済み記録がちょうど一件ではない場合。</exception>
    static string? ReadUserId(KizamuDatabase database, Guid recordId) =>
        (from record in database.TimeRecords
         where record.Id == recordId
         select record.UserId).Single();
}
