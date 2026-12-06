using System.Diagnostics;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;
using Microsoft.EntityFrameworkCore.Diagnostics;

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

    /// <summary>開始時刻と逆順に追加した記録が、SQLiteの一覧に追加順で並ぶことを確かめます。</summary>
    [Fact(Skip = "SQLite保存順 1: 保存順のスキーマ変更とマイグレーションに着手するときに解除する")]
    public void SQLiteで本人の記録を二件追加すると一覧は追加順に並びます()
    {
        var (tested, database) = ArrangeForSQLiteで本人の記録を二件追加すると一覧は追加順に並びます();
        using var 保存先 = database;
        var 後の開始時刻の記録 = TimeRecord.Start(本人の記録.StartedAt.AddHours(1));

        tested.For(本人).Add(後の開始時刻の記録);
        tested.For(本人).Add(本人の記録);

        tested.For(本人).All.Should().Equal(後の開始時刻の記録, 本人の記録);
    }

    /// <summary>順序未指定の取得を逆順にするSQLite接続を、このテスト専用に開きます。</summary>
    static (DatabaseUserTimeRecordRepositoryProvider Provider, DatabaseTimeRecordRepository Database)
        ArrangeForSQLiteで本人の記録を二件追加すると一覧は追加順に並びます()
    {
        var databaseName = $"order-test-{Guid.NewGuid():N}";
        IDisposable? eventSubscription = null;
        using var listenerSubscription = DiagnosticListener.AllListeners.Subscribe(
            new Observer<DiagnosticListener>(listener =>
            {
                if (listener.Name == "Microsoft.EntityFrameworkCore")
                    eventSubscription = listener.Subscribe(
                        new Observer<KeyValuePair<string, object?>>(entry =>
                        {
                            if (entry.Key == RelationalEventId.ConnectionOpened.Name &&
                                entry.Value is ConnectionEndEventData opened &&
                                opened.Connection.ConnectionString.Contains(databaseName, StringComparison.Ordinal))
                            {
                                using var command = opened.Connection.CreateCommand();
                                command.CommandText = "PRAGMA reverse_unordered_selects = ON";
                                command.ExecuteNonQuery();
                            }
                        }));
            }));
        try
        {
            var database = new DatabaseTimeRecordRepository($"Data Source={databaseName};Mode=Memory;Cache=Private");
            return (new(database), database);
        }
        finally
        {
            eventSubscription?.Dispose();
        }
    }

    /// <summary>保存済みの未終了記録を終了した後、本人の一覧から元の識別子と指定した終了時刻を取得できることを確かめます。</summary>
    [Fact]
    public void SQLiteで本人の記録を終了すると一覧には元の識別子と指定した終了時刻を持つ記録が1件残ります()
    {
        var tested = ArrangeForSQLiteで本人の記録を終了すると一覧には元の識別子と指定した終了時刻を持つ記録が1件残ります();
        var 終了時刻 = 本人の記録.StartedAt.AddHours(1);

        tested.For(本人).Update(本人の記録.Id, it => it.End(終了時刻));

        tested.For(本人).All.Should().Equal(
            new TimeRecord(本人の記録.Id, 本人の記録.StartedAt, 終了時刻));
    }

    /// <summary>インメモリSQLiteに本人の未終了記録を保存します。</summary>
    DatabaseUserTimeRecordRepositoryProvider
        ArrangeForSQLiteで本人の記録を終了すると一覧には元の識別子と指定した終了時刻を持つ記録が1件残ります()
    {
        database.AddFor(本人, 本人の記録);
        return Arrange利用者別の保存先();
    }

    /// <summary>別の利用者の保存先で本人の記録を終了しようとしても、記録の不在が報告され、本人の一覧は変わらないことを確かめます。</summary>
    [Fact]
    public void 他人の記録を終了しようとすると見つからず所有者の一覧は元の記録1件のままです()
    {
        var (tested, 別の利用者) = ArrangeFor他人の記録を終了しようとすると見つからず所有者の一覧は元の記録1件のままです();

        var 他人の記録を終了する =
            () => tested.For(別の利用者).Update(本人の記録.Id, it => it.End(it.StartedAt.AddHours(1)));

        他人の記録を終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
        tested.For(本人).All.Should().Equal(本人の記録);
    }

    /// <summary>本人の未終了記録をSQLiteに保存し、更新を要求する別の利用者を用意します。</summary>
    (DatabaseUserTimeRecordRepositoryProvider Provider, User 別の利用者)
        ArrangeFor他人の記録を終了しようとすると見つからず所有者の一覧は元の記録1件のままです()
    {
        database.AddFor(本人, 本人の記録);
        return (Arrange利用者別の保存先(), new("other-user"));
    }

    /// <summary>診断イベントを指定した処理へ渡します。</summary>
    /// <typeparam name="T">診断イベントの型。</typeparam>
    /// <param name="onNext">受信したイベントを扱う処理。</param>
    sealed class Observer<T>(Action<T> onNext) : IObserver<T>
    {
        /// <inheritdoc />
        public void OnNext(T value) => onNext(value);
        /// <inheritdoc />
        public void OnCompleted() { }
        /// <inheritdoc />
        public void OnError(Exception error) => throw error;
    }

    /// <summary>このテストのSQLiteを使う利用者別の保存先を用意します。</summary>
    DatabaseUserTimeRecordRepositoryProvider Arrange利用者別の保存先() => new(database);
}
