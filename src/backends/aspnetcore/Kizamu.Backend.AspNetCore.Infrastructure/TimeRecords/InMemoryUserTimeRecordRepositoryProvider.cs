using System.Collections.Concurrent;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>記録を開始した利用者ごとに、独立した保存先をメモリに保持します。</summary>
public sealed class InMemoryUserTimeRecordRepositoryProvider : IUserTimeRecordRepositoryProvider
{
    readonly ConcurrentDictionary<User, InMemoryTimeRecordRepository> repositories = new();

    /// <inheritdoc />
    public ITimeRecordRepository GetOrCreate(User user) => repositories.GetOrAdd(user, static _ => new());

    /// <inheritdoc />
    public ITimeRecordRepository? Find(User user) => repositories.GetValueOrDefault(user);
}
