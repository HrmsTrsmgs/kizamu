using System.Diagnostics;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>順序未指定の取得を反転する設定でSQLiteの保存先を用意します。</summary>
static class OrderedSqliteTestSupport
{
    /// <summary>順序未指定の取得を逆順にするSQLite接続を開きます。</summary>
    public static DatabaseTimeRecordRepository CreateDatabaseWithReversedUnorderedSelects()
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
            return new DatabaseTimeRecordRepository($"Data Source={databaseName};Mode=Memory;Cache=Private");
        }
        finally
        {
            eventSubscription?.Dispose();
        }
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
}
