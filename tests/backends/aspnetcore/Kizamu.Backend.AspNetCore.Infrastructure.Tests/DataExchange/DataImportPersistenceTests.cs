using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Database;
using Kizamu.Backend.AspNetCore.Infrastructure.DataExchange;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Backend.AspNetCore.TestSupport;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.DataExchange;

/// <summary>本人データを取り込む際の保存境界を検証します。</summary>
public sealed class DataImportPersistenceTests : IDisposable
{
    /// <summary>テストごとに分離されたSQLiteファイル。</summary>
    readonly TemporarySqliteDatabaseFile ファイル = new();
    /// <summary>取り込みと一覧取得を行う本人。</summary>
    readonly User 本人 = new("first-user");
    /// <summary>本人データの取り込み先。</summary>
    readonly DatabaseDataImportRepository tested;
    /// <summary>プロジェクトの一覧取得に使う保存先。</summary>
    readonly DatabaseProjectRepository プロジェクト保存先;
    /// <summary>作業記録の一覧取得に使う保存先。</summary>
    readonly DatabaseTimeRecordRepository 記録保存先;
    /// <summary>取り込み前に保存したプロジェクト。</summary>
    readonly Project 既存プロジェクト;
    /// <summary>取り込み前に保存した終了済み記録。</summary>
    readonly TimeRecord 既存記録;

    /// <summary>分離された保存先に本人の既存データを用意します。</summary>
    public DataImportPersistenceTests()
    {
        (既存プロジェクト, 既存記録) =
            Arrange既存データ(ファイル.ConnectionString, 本人);
        tested = new DatabaseDataImportRepository(ファイル.ConnectionString);
        プロジェクト保存先 = new DatabaseProjectRepository(ファイル.ConnectionString);
        記録保存先 = new DatabaseTimeRecordRepository(ファイル.ConnectionString);
    }

    /// <summary>保存先と一時ファイルを解放します。</summary>
    public void Dispose()
    {
        記録保存先.Dispose();
        プロジェクト保存先.Dispose();
        tested.Dispose();
        ファイル.Dispose();
    }

    /// <summary>本人への一括追記後、既存データと追加したデータを所属を含めて一覧から取得できることを確かめます。</summary>
    [Fact]
    public void 本人に一括追記すると既存と追加したプロジェクトと記録を一覧から取得できます()
    {
        var 新規プロジェクト = new Project("新規", "imported");
        var 新規記録 = Arrange新規プロジェクトに属する終了済み記録(新規プロジェクト);

        tested.AppendFor(本人, [新規プロジェクト], [新規記録]);

        new DatabaseUserProjectRepositoryProvider(プロジェクト保存先).For(本人).All
            .Should().BeEquivalentTo([既存プロジェクト, 新規プロジェクト]);
        new DatabaseUserTimeRecordRepositoryProvider(記録保存先).For(本人).All
            .Should().BeEquivalentTo([既存記録, 新規記録]);
    }

    /// <summary>新しいプロジェクトと作業記録を一括で追記する途中に失敗した場合に、既存データが両方とも維持されることを確かめます。</summary>
    [Fact]
    public void 追記の一括保存中に失敗するとプロジェクトと作業記録の両方が取り込み前のままです()
    {
        ArrangeFor追記の一括保存中に失敗するとプロジェクトと作業記録の両方が取り込み前のままです(ファイル.ConnectionString);
        var 新規プロジェクト = new Project("新規", "imported");
        var 新規記録 = Arrange新規プロジェクトに属する終了済み記録(新規プロジェクト);

        var 追記する = () => tested.AppendFor(本人, [新規プロジェクト], [新規記録]);

        var 例外 = Assert.ThrowsAny<Exception>(追記する);
        例外.ToString().Should().Contain("one imported item was written");
        var プロジェクト =
            new DatabaseUserProjectRepositoryProvider(プロジェクト保存先).For(本人).All.Should().ContainSingle().Which;
        プロジェクト.Id.Should().Be(既存プロジェクト.Id);
        プロジェクト.Name.Should().Be(既存プロジェクト.Name);
        プロジェクト.IsArchived.Should().Be(既存プロジェクト.IsArchived);
        var 記録 =
            new DatabaseUserTimeRecordRepositoryProvider(記録保存先).For(本人).All.Should().ContainSingle().Which;
        記録.Id.Should().Be(既存記録.Id);
        記録.StartedAt.Should().Be(既存記録.StartedAt);
        記録.EndedAt.Should().Be(既存記録.EndedAt);
        記録.Project.Should().NotBeNull();
        記録.Project.Id.Should().Be(既存プロジェクト.Id);
        記録.Project.Name.Should().Be(既存プロジェクト.Name);
    }

    /// <summary>新規プロジェクトか記録の一方を書き込んだ後、もう一方のINSERTを失敗させます。</summary>
    /// <param name="接続文字列">テスト用SQLiteの接続情報。</param>
    static void ArrangeFor追記の一括保存中に失敗するとプロジェクトと作業記録の両方が取り込み前のままです(string 接続文字列)
    {
        using var database = KizamuDatabase.Open(接続文字列);
        database.Database.ExecuteSqlRaw("""
            CREATE TRIGGER FailSecondImportProject BEFORE INSERT ON Projects
            WHEN NEW.Id = 'imported' AND NEW.UserId = 'first-user'
                AND EXISTS (SELECT 1 FROM TimeRecords WHERE ProjectId = 'imported' AND UserId = 'first-user')
            BEGIN
                SELECT RAISE(ABORT, 'one imported item was written');
            END;
            """);
        database.Database.ExecuteSqlRaw("""
            CREATE TRIGGER FailSecondImportRecord BEFORE INSERT ON TimeRecords
            WHEN NEW.ProjectId = 'imported' AND NEW.UserId = 'first-user'
                AND EXISTS (SELECT 1 FROM Projects WHERE Id = 'imported' AND UserId = 'first-user')
            BEGIN
                SELECT RAISE(ABORT, 'one imported item was written');
            END;
            """);
    }

    /// <summary>新しいプロジェクトと作業記録の一方を書き込んだ後に失敗した場合の保存状態を検討します。</summary>
    [Fact(Skip = "順不同の一括保存で一方の書き込み後に失敗する場合の保証が合意され、保存境界が決まったら解除します。")]
    public void 追記の一括保存で一方の書き込み後に失敗すると両方が取り込み前のままです() =>
        Assert.Fail(
            "本人の既存プロジェクト1件とそれに属する終了済み記録1件を保存します。異なるプロジェクトと記録を一括追記し、どちらが先かにかかわらず一方の書き込み後、もう一方の書き込み前に失敗を発生させます。失敗後、通常の本人別一覧で両方が既存の1件だけであり、識別子・名前・アーカイブ状態・開始終了時刻・所属が元の値のままであることを確認します。");

    /// <summary>プロジェクトと作業記録を一括で再構築する途中に失敗した場合に、既存データが両方とも維持されることを確かめます。</summary>
    [Fact(Skip = "[取り込み時の保存 2] プロジェクトと作業記録の原子的な再構築の保存境界が決まり、一括保存の途中に失敗を発生させられるようになったら解除します。")]
    public void 再構築の一括保存中に失敗するとプロジェクトと作業記録の両方が取り込み前のままです() =>
        Assert.Fail(
            "本人の既存プロジェクト1件とそれに属する終了済み記録1件を保存します。異なるプロジェクト1件とそれに属する終了済み記録1件で再構築し、既存データの置き換え処理が始まった後、新しいデータの保存が完了する前に保存失敗を発生させます。操作の失敗後、通常の一覧取得で両方が元の1件だけであり、既存の識別子・名前・アーカイブ状態・開始終了時刻・所属が元の値であることを確認します。");

    /// <summary>指定したプロジェクトに属する取り込み用の終了済み記録を作ります。</summary>
    /// <param name="プロジェクト">記録の所属先。</param>
    /// <returns>取り込み用の終了済み記録。</returns>
    static TimeRecord Arrange新規プロジェクトに属する終了済み記録(Project プロジェクト) =>
        new(
            Guid.Parse("019cde5b-4c00-7000-8000-000000000002"),
            DateTimeOffset.UnixEpoch.AddDays(1),
            DateTimeOffset.UnixEpoch.AddDays(1).AddHours(1),
            プロジェクト);

    /// <summary>本人の既存プロジェクトと終了済み記録を保存します。</summary>
    /// <param name="接続文字列">テスト用SQLiteの接続情報。</param>
    /// <param name="本人">既存データの所有者。</param>
    /// <returns>保存した既存プロジェクトとそれに属する終了済み記録。</returns>
    static (Project プロジェクト, TimeRecord 記録) Arrange既存データ(
        string 接続文字列, User 本人)
    {
        var プロジェクト = new Project("既存", "existing") { IsArchived = false };
        var 記録 = new TimeRecord(
            Guid.Parse("019cde5b-4c00-7000-8000-000000000001"),
            DateTimeOffset.UnixEpoch,
            DateTimeOffset.UnixEpoch.AddHours(1),
            プロジェクト);
        using (var プロジェクト保存先 = new DatabaseProjectRepository(接続文字列))
            new DatabaseUserProjectRepositoryProvider(プロジェクト保存先).For(本人).Add(プロジェクト);
        using (var 記録保存先 = new DatabaseTimeRecordRepository(接続文字列))
            new DatabaseUserTimeRecordRepositoryProvider(記録保存先).For(本人).Add(記録);
        return (プロジェクト, 記録);
    }
}
