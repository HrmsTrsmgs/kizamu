using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>SQLiteを使う利用者別の作業記録の保存先を検証します。</summary>
public sealed class DatabaseUserTimeRecordRepositoryProviderTests
{
    /// <summary>同じSQLiteに二人分の記録があるとき、指定した利用者の一覧には本人の記録だけが含まれることを確かめます。</summary>
    [Fact]
    public void SQLiteに二人分の記録があるとき指定した利用者の一覧には本人の記録だけが含まれます()
    {
        var (database, tested, 本人, 本人の記録) =
            ArrangeForSQLiteに二人分の記録があるとき指定した利用者の一覧には本人の記録だけが含まれます();

        using (database)
            tested.For(本人).All.Should().Equal(本人の記録);
    }

    /// <summary>一つのインメモリSQLiteに利用者が異なる二つの記録を保存します。</summary>
    static (DatabaseTimeRecordRepository Database, IUserTimeRecordRepositoryProvider Provider, User 本人, TimeRecord 本人の記録)
        ArrangeForSQLiteに二人分の記録があるとき指定した利用者の一覧には本人の記録だけが含まれます()
    {
        var database = new DatabaseTimeRecordRepository("Data Source=:memory:");
        var 本人 = new User("first-user");
        var 本人の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);
        database.AddFor(本人, 本人の記録);
        database.AddFor(new("second-user"), TimeRecord.Start(DateTimeOffset.UnixEpoch.AddHours(1)));
        return (database, new DatabaseUserTimeRecordRepositoryProvider(database), 本人, 本人の記録);
    }
}
