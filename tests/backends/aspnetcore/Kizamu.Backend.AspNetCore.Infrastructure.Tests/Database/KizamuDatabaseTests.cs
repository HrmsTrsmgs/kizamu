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

    /// <summary>インメモリの接続を開いてスキーマを作り、コンテキストの寿命まで保存先を保持します。</summary>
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

    /// <summary>
    /// Sequence列がなく識別子が主キーである以前のマイグレーション定義で作った保存先でも、
    /// 保存済みの記録を保ったまま新しい記録を追加できることを確かめます。
    /// </summary>
    [Trait("Category", "Integration")]
    [Fact]
    public void 以前のマイグレーション定義で作った保存先を開いて記録を追加すると保存済みの記録を保ったまま二件読めます()
    {
        ArrangeFor以前のマイグレーション定義で作った保存先を開いて記録を追加すると保存済みの記録を保ったまま二件読めます();
        var 追加する記録 =
            new StoredTimeRecord(Guid.NewGuid(), 未終了の記録.StartedAt.AddHours(1), null) { UserId = "first-user" };

        using var tested = KizamuDatabase.Open(ファイル.ConnectionString);
        tested.TimeRecords.Add(追加する記録);
        tested.SaveChanges();

        var 読み戻した記録 =
            from record in tested.TimeRecords.AsNoTracking().AsEnumerable()
            select (record.Id, record.StartedAt, record.EndedAt, record.UserId);
        読み戻した記録.Should().BeEquivalentTo<(Guid, DateTimeOffset, DateTimeOffset?, string?)>(
            [
                (記録ID, 未終了の記録.StartedAt, null, "first-user"),
                (追加する記録.Id, 追加する記録.StartedAt, null, "first-user"),
            ]);
    }

    /// <summary>
    /// 以前の InitialTimeRecordDatabase と AddUserIdToTimeRecords が作る表と適用履歴をSQLで再現し、
    /// 本人の未終了の記録を一件保存して閉じます。
    /// </summary>
    void ArrangeFor以前のマイグレーション定義で作った保存先を開いて記録を追加すると保存済みの記録を保ったまま二件読めます()
    {
        using var database = CreateConfiguredDatabase(ファイル.ConnectionString);
        database.Database.ExecuteSqlRaw(
            """
            CREATE TABLE "__EFMigrationsHistory" (
                "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
                "ProductVersion" TEXT NOT NULL
            );
            CREATE TABLE "TimeRecords" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_TimeRecords" PRIMARY KEY,
                "StartedAt" TEXT NOT NULL,
                "EndedAt" TEXT NULL,
                "UserId" TEXT NULL
            );
            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES
                ('20261201151923_InitialTimeRecordDatabase', '11.0.0'),
                ('20261201164016_AddUserIdToTimeRecords', '11.0.0');
            """);
        database.Database.ExecuteSql(
            $"""
            INSERT INTO "TimeRecords" ("Id", "StartedAt", "UserId")
            VALUES ({記録ID}, {未終了の記録.StartedAt}, 'first-user')
            """);
    }

    /// <summary>指定した記録に利用者IDを設定して保存します。</summary>
    static void SaveRecord(KizamuDatabase database, Guid recordId, string userId)
    {
        database.TimeRecords.Add(new(recordId, DateTimeOffset.UnixEpoch, null) { UserId = userId });
        database.SaveChanges();
    }

    /// <summary>記録IDで保存済みの行を特定し、利用者IDだけを問い合わせます。</summary>
    static string? ReadUserId(KizamuDatabase database, Guid recordId) =>
        (from record in database.TimeRecords
         where record.Id == recordId
         select record.UserId).Single();
}
