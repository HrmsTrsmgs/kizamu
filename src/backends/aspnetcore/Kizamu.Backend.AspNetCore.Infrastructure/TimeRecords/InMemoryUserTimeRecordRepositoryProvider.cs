using System.Collections.Concurrent;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>利用者ごとに独立した保存先をメモリに保持します。</summary>
public sealed class InMemoryUserTimeRecordRepositoryProvider : IUserTimeRecordRepositoryProvider
{
    readonly ConcurrentDictionary<User, InMemoryTimeRecordRepository> repositories = new();

    /// <inheritdoc />
    public ITimeRecordRepository For(User user) => repositories.GetOrAdd(user, static _ => new());
}
