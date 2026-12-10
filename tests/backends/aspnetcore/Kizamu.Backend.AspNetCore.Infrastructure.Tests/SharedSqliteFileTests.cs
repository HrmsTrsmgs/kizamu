using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Backend.AspNetCore.TestSupport;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests;

/// <summary>作業記録とプロジェクトの保存先が共有する一つのSQLiteファイルで、両方を利用できることを検証します。</summary>
public sealed class SharedSqliteFileTests : IDisposable
{
    /// <summary>二種類の保存先が共有する、テストケースごとのSQLiteファイルです。ケースの終了時に削除します。</summary>
    readonly TemporarySqliteDatabaseFile ファイル = new();

    /// <summary>プロジェクトを登録する利用者です。</summary>
    readonly User 本人 = new("first-user");

    /// <summary>ファイルに保存するプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");

    /// <summary>ファイルに保存する未終了の作業記録です。</summary>
    readonly TimeRecord 記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);

    /// <summary>このケースのSQLiteファイルを削除します。</summary>
    public void Dispose() => ファイル.Dispose();

    /// <summary>Projectsテーブルだけがあるファイルでも、作業記録の保存先を開いて追加できることを確かめます。</summary>
    [Trait("Category", "Integration")]
    [Fact(Skip = "永続化 6: SQLiteファイルの共有を確かめる追加例の登録で、今回は有効にするテストを選ばないため。永続化 5のテストが通ったら解除します。")]
    public void プロジェクトを保存したSQLiteファイルにも作業記録を保存できます()
    {
        ArrangeForプロジェクトを保存したSQLiteファイルにも作業記録を保存できます();

        using var tested = new DatabaseTimeRecordRepository(ファイル.ConnectionString);
        tested.Add(記録);

        tested.All.Should().Equal(記録);
    }

    /// <summary>プロジェクトを一件保存し、保存先の接続を閉じておきます。</summary>
    void ArrangeForプロジェクトを保存したSQLiteファイルにも作業記録を保存できます()
    {
        using var database = new DatabaseProjectRepository(ファイル.ConnectionString);
        new DatabaseUserProjectRepositoryProvider(database).For(本人).Add(開発);
    }

    /// <summary>TimeRecordsテーブルだけがあるファイルでも、プロジェクトの保存先を開いて追加できることを確かめます。</summary>
    [Trait("Category", "Integration")]
    [Fact(Skip = "永続化 7: SQLiteファイルの共有を確かめる追加例の登録で、今回は有効にするテストを選ばないため。永続化 6のテストが通ったら解除します。")]
    public void 作業記録を保存したSQLiteファイルにもプロジェクトを保存できます()
    {
        ArrangeFor作業記録を保存したSQLiteファイルにもプロジェクトを保存できます();

        using var database = new DatabaseProjectRepository(ファイル.ConnectionString);
        var tested = new DatabaseUserProjectRepositoryProvider(database).For(本人);
        tested.Add(開発);

        tested.All.Should().ContainSingle().Which.Should().BeEquivalentTo(開発);
    }

    /// <summary>作業記録を一件保存し、保存先の接続を閉じておきます。</summary>
    void ArrangeFor作業記録を保存したSQLiteファイルにもプロジェクトを保存できます()
    {
        using var database = new DatabaseTimeRecordRepository(ファイル.ConnectionString);
        database.Add(記録);
    }
}
