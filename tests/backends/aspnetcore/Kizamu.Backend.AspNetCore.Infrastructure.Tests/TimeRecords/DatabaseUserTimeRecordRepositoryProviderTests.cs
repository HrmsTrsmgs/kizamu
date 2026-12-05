using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>SQLiteを使う利用者別の作業記録の保存先を検証します。</summary>
public sealed class DatabaseUserTimeRecordRepositoryProviderTests : IDisposable
{
    /// <summary>テストごとに独立したインメモリSQLiteです。</summary>
    readonly DatabaseTimeRecordRepository database = new("Data Source=:memory:");
    /// <summary>読み書きの対象となる利用者です。</summary>
    readonly User 本人 = new("first-user");
    /// <summary>本人の保存先に追加する作業記録です。</summary>
    readonly TimeRecord 本人の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);

    /// <summary>テストで使用したSQLite接続を解放します。</summary>
    public void Dispose() => database.Dispose();

    /// <summary>同じSQLiteに二人分の記録があるとき、指定した利用者の一覧には本人の記録だけが含まれることを確かめます。</summary>
    [Fact]
    public void SQLiteに二人分の記録があるとき指定した利用者の一覧には本人の記録だけが含まれます()
    {
        var tested = ArrangeForSQLiteに二人分の記録があるとき指定した利用者の一覧には本人の記録だけが含まれます();

        tested.For(本人).All.Should().Equal(本人の記録);
    }

    /// <summary>一つのインメモリSQLiteに利用者が異なる二つの記録を保存します。</summary>
    IUserTimeRecordRepositoryProvider ArrangeForSQLiteに二人分の記録があるとき指定した利用者の一覧には本人の記録だけが含まれます()
    {
        database.AddFor(本人, 本人の記録);
        database.AddFor(new("second-user"), TimeRecord.Start(DateTimeOffset.UnixEpoch.AddHours(1)));
        return Arrange利用者別の保存先();
    }

    /// <summary>空のSQLiteに本人の記録を追加し、保存先を取得し直したときにその記録が1件だけ返ることを確かめます。</summary>
    [Fact]
    public void SQLiteの空の保存先に記録を追加すると本人の一覧はその記録1件になります()
    {
        var tested = Arrange利用者別の保存先();

        tested.For(本人).Add(本人の記録);

        tested.For(本人).All.Should().Equal(本人の記録);
    }

    /// <summary>このテストのSQLiteを使う利用者別の保存先を用意します。</summary>
    DatabaseUserTimeRecordRepositoryProvider Arrange利用者別の保存先() => new(database);
}
