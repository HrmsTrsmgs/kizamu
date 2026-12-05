using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>SQLiteを使う利用者別の作業記録の保存先を提供します。</summary>
/// <param name="database">呼び出し側が接続を管理するSQLiteの作業記録リポジトリ。</param>
internal sealed class DatabaseUserTimeRecordRepositoryProvider(DatabaseTimeRecordRepository database)
    : IUserTimeRecordRepositoryProvider
{
    /// <inheritdoc />
    public ITimeRecordRepository For(User user) => new UserTimeRecordRepository(database, user);

    /// <summary>既存のSQLiteリポジトリを参照する暫定の保存先です。</summary>
    /// <param name="database">作業記録を格納するSQLiteリポジトリ。</param>
    sealed class UserTimeRecordRepository(DatabaseTimeRecordRepository database, User user) : ITimeRecordRepository
    {
        /// <inheritdoc />
        public IEnumerable<TimeRecord> All => database.ReadFor(user);

        /// <inheritdoc />
        public void Add(TimeRecord timeRecord) => throw new NotImplementedException();

        /// <inheritdoc />
        public TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update) => throw new NotImplementedException();
    }
}
