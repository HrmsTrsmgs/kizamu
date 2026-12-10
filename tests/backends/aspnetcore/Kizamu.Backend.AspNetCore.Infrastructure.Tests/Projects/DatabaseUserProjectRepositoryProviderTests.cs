using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Projects;

/// <summary>SQLiteを使う利用者別のプロジェクトの保存先を検証します。</summary>
public sealed class DatabaseUserProjectRepositoryProviderTests
{
    /// <summary>プロジェクトを登録する利用者です。</summary>
    readonly User 本人 = new("first-user");

    /// <summary>最初に登録するプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");

    /// <summary>二番目に登録するプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");

    /// <summary>順序未指定の取得が逆順になる設定でも、一覧が登録した順に並ぶことを確かめます。</summary>
    [Fact(Skip = "永続化 8: プロジェクトの登録順を確かめる追加例の登録で、今回は有効にするテストを選ばないため。永続化 7のテストが通ったら解除します。")]
    public void SQLiteで順序未指定の取得を反転する設定でも本人のプロジェクト一覧は登録順に返ります()
    {
        var (tested, database) = ArrangeForSQLiteで順序未指定の取得を反転する設定でも本人のプロジェクト一覧は登録順に返ります();
        using var 保存先 = database;

        tested.For(本人).Add(開発);
        tested.For(本人).Add(調査);

        tested.For(本人).All.Select(it => it.Name).Should().Equal(開発.Name, 調査.Name);
    }

    /// <summary>順序未指定の取得を逆順にするSQLiteを使い、利用者別の保存先を用意します。</summary>
    /// <returns>空の利用者別の保存先と、その接続を持つリポジトリを返します。リポジトリは呼び出し側が破棄します。</returns>
    static (DatabaseUserProjectRepositoryProvider Provider, DatabaseProjectRepository Database)
        ArrangeForSQLiteで順序未指定の取得を反転する設定でも本人のプロジェクト一覧は登録順に返ります()
    {
        var database = OrderedSqliteTestSupport.CreateDatabaseWithReversedUnorderedSelects(
            connectionString => new DatabaseProjectRepository(connectionString));
        return (new(database), database);
    }
}
